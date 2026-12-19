using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.DTOs;
using CarRental.Application.Services;
using CarRental.Domain.Entities;
using CarRental.Domain.Enums;
using CarRental.Domain.Exceptions;
using FluentAssertions;
using Moq;
using System.Reflection;
using Xunit;

namespace CarRental.UnitTests.Application;

public class RentalRequestServiceTests
{
    [Fact]
    public async Task CreateRequestAsync_ShouldThrow_WhenRequestedPeriodOverlaps()
    {
        ServiceParts parts = CreateServiceParts();
        User user = CreateUser(UserRole.Client);
        Car car = CreateCar();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var dto = new CreateRentalRequestDto(car.Id, today.AddDays(1), today.AddDays(4));

        parts.UserRepo
            .Setup(repo => repo.GetByIdWithRolesAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        parts.CarRepo
            .Setup(repo => repo.GetByIdAsync(car.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(car);
        parts.RequestRepo
            .Setup(repo => repo.HasOverlappingRequestsAsync(car.Id, dto.StartDate, dto.EndDate, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Func<Task> act = () => parts.Service.CreateRequestAsync(dto, user.Id);

        await act.Should().ThrowExactlyAsync<CarNotAvailableException>();
        parts.RequestRepo.Verify(repo => repo.Add(It.IsAny<RentalRequest>()), Times.Never);
        parts.UnitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateRequestAsync_ShouldApproveAutomatically_WhenClientIsManager()
    {
        ServiceParts parts = CreateServiceParts();
        User user = CreateUser(UserRole.Client, UserRole.Manager);
        Car car = CreateCar();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var dto = new CreateRentalRequestDto(car.Id, today.AddDays(1), today.AddDays(4));
        RentalRequest? savedRequest = null;
        RentalContract? savedContract = null;

        parts.UserRepo
            .Setup(repo => repo.GetByIdWithRolesAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        parts.CarRepo
            .Setup(repo => repo.GetByIdAsync(car.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(car);
        parts.RequestRepo
            .Setup(repo => repo.HasOverlappingRequestsAsync(car.Id, dto.StartDate, dto.EndDate, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        parts.RequestRepo
            .Setup(repo => repo.Add(It.IsAny<RentalRequest>()))
            .Callback<RentalRequest>(request =>
            {
                Attach(request, user, car);
                savedRequest = request;
            });
        parts.ContractRepo
            .Setup(repo => repo.Add(It.IsAny<RentalContract>()))
            .Callback<RentalContract>(contract => savedContract = contract);
        parts.CarRepo
            .Setup(repo => repo.Update(car));
        parts.RequestRepo
            .Setup(repo => repo.Update(It.IsAny<RentalRequest>()));
        parts.RequestRepo
            .Setup(repo => repo.GetByIdWithDetailsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => savedRequest);
        parts.UnitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        RentalRequestDto result = await parts.Service.CreateRequestAsync(dto, user.Id);

        result.Status.Should().Be(RentalRequestStatus.Approved);
        car.Status.Should().Be(CarStatus.Rented);
        savedContract.Should().NotBeNull();
        savedContract?.BasePrice.Should().Be(240m);
        parts.ContractRepo.Verify(repo => repo.Add(It.IsAny<RentalContract>()), Times.Once);
    }

    [Fact]
    public async Task CompleteRentalAsync_ShouldCompleteContractRequestAndCar()
    {
        ServiceParts parts = CreateServiceParts();
        User user = CreateUser(UserRole.Client);
        Car car = CreateCar();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var request = new RentalRequest(Guid.NewGuid(), user.Id, car.Id, today.AddDays(1), today.AddDays(4));
        Attach(request, user, car);
        request.Approve();
        car.Rent();
        var contract = new RentalContract(Guid.NewGuid(), request.Id, 240m);
        var dto = new CompleteRentalDto(today.AddDays(6), 50m);

        parts.RequestRepo
            .Setup(repo => repo.GetByIdWithDetailsAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        parts.ContractRepo
            .Setup(repo => repo.GetByRentalRequestIdAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contract);
        parts.ContractRepo
            .Setup(repo => repo.Update(contract));
        parts.RequestRepo
            .Setup(repo => repo.Update(request));
        parts.CarRepo
            .Setup(repo => repo.Update(car));
        parts.UnitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        RentalContractDto result = await parts.Service.CompleteRentalAsync(request.Id, dto);

        request.Status.Should().Be(RentalRequestStatus.Completed);
        car.Status.Should().Be(CarStatus.Available);
        result.LateFee.Should().Be(240m);
        result.DamageFee.Should().Be(50m);
        result.TotalPrice.Should().Be(530m);
    }

    private static ServiceParts CreateServiceParts()
    {
        var requestRepo = new Mock<IRentalRequestRepository>(MockBehavior.Strict);
        var contractRepo = new Mock<IRentalContractRepository>(MockBehavior.Strict);
        var carRepo = new Mock<ICarRepository>(MockBehavior.Strict);
        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var eligibility = new RentalEligibilityService();
        var settingsRepo = new Mock<ISystemSettingsRepository>();
        settingsRepo
            .Setup(repo => repo.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(SystemSettings.CreateDefault());
        var pricing = new RentalPricingService(settingsRepo.Object);
        var service = new RentalRequestService(
            requestRepo.Object,
            contractRepo.Object,
            carRepo.Object,
            userRepo.Object,
            unitOfWork.Object,
            eligibility,
            pricing);

        return new ServiceParts(service, requestRepo, contractRepo, carRepo, userRepo, unitOfWork);
    }

    private static User CreateUser(params UserRole[] roles)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var user = new User(
            Guid.NewGuid(),
            $"user_{Guid.NewGuid():N}",
            "hash",
            "Test",
            "User",
            today.AddYears(-30),
            today.AddYears(-10),
            "user@example.com");

        foreach (UserRole role in roles)
        {
            user.AddRole(new Role(Guid.NewGuid(), role));
        }

        return user;
    }

    private static Car CreateCar() =>
        new(Guid.NewGuid(), "1HGCM82633A004352", "Toyota", "Camry", 2022, CarCategory.Economy, 80m, 10_000);

    private static void Attach(RentalRequest request, User user, Car car)
    {
        SetField(request, "_user", user);
        SetField(request, "_car", car);
    }

    private static void SetField<TValue>(object instance, string fieldName, TValue value)
    {
        FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"Field '{fieldName}' was not found.");

        field.SetValue(instance, value);
    }

    private sealed record ServiceParts(
        RentalRequestService Service,
        Mock<IRentalRequestRepository> RequestRepo,
        Mock<IRentalContractRepository> ContractRepo,
        Mock<ICarRepository> CarRepo,
        Mock<IUserRepository> UserRepo,
        Mock<IUnitOfWork> UnitOfWork);
}
