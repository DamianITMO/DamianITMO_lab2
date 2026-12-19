using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.DTOs;
using CarRental.Application.Services;
using CarRental.Domain.Entities;
using CarRental.Domain.Enums;
using CarRental.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace CarRental.UnitTests.Application;

public class CarCatalogServiceTests
{
    [Fact]
    public async Task AddCarAsync_ShouldCreateCarAndSave_WhenVinIsUnique()
    {
        var carRepo = new Mock<ICarRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        Car? savedCar = null;
        var dto = new CreateCarDto("1HGCM82633A004352", "Toyota", "Camry", 2022, CarCategory.Standard, 90m, 15_000);

        carRepo
            .Setup(repo => repo.ExistsByVinAsync(dto.Vin, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        carRepo
            .Setup(repo => repo.Add(It.IsAny<Car>()))
            .Callback<Car>(car => savedCar = car);
        unitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var service = new CarCatalogService(carRepo.Object, unitOfWork.Object);

        CarDto result = await service.AddCarAsync(dto);

        result.Vin.Should().Be(dto.Vin);
        result.PricePerDay.Should().Be(dto.PricePerDay);
        savedCar.Should().NotBeNull();
        savedCar?.Status.Should().Be(CarStatus.Available);
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddCarAsync_ShouldThrowDuplicateVin_WhenVinAlreadyExists()
    {
        var carRepo = new Mock<ICarRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var dto = new CreateCarDto("1HGCM82633A004352", "Toyota", "Camry", 2022, CarCategory.Economy, 80m, 10_000);

        carRepo
            .Setup(repo => repo.ExistsByVinAsync(dto.Vin, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new CarCatalogService(carRepo.Object, unitOfWork.Object);

        Func<Task> act = () => service.AddCarAsync(dto);

        await act.Should().ThrowExactlyAsync<DuplicateVinException>();
        carRepo.Verify(repo => repo.Add(It.IsAny<Car>()), Times.Never);
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ChangeCarStatusAsync_ShouldSendAvailableCarToMaintenance()
    {
        var carRepo = new Mock<ICarRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        Car car = CreateCar();

        carRepo
            .Setup(repo => repo.GetByIdAsync(car.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(car);
        carRepo
            .Setup(repo => repo.Update(car));
        unitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var service = new CarCatalogService(carRepo.Object, unitOfWork.Object);

        await service.ChangeCarStatusAsync(car.Id, CarStatus.UnderMaintenance);

        car.Status.Should().Be(CarStatus.UnderMaintenance);
        carRepo.Verify(repo => repo.Update(car), Times.Once);
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChangeCarNameAsync_ShouldUpdateNameAndSave_WhenCarExists()
    {
        var carRepo = new Mock<ICarRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        Car car = CreateCar();
        var dto = new UpdateCarNameDto("Audi", "A4");

        carRepo
            .Setup(repo => repo.GetByIdAsync(car.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(car);
        carRepo
            .Setup(repo => repo.Update(car));
        unitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var service = new CarCatalogService(carRepo.Object, unitOfWork.Object);

        await service.ChangeCarNameAsync(car.Id, dto);

        car.Make.Should().Be("Audi");
        car.Model.Should().Be("A4");
        carRepo.Verify(repo => repo.Update(car), Times.Once);
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChangeCarNameAsync_ShouldThrow_WhenCarNotFound()
    {
        var carRepo = new Mock<ICarRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var carId = Guid.NewGuid();
        var dto = new UpdateCarNameDto("Audi", "A4");

        carRepo
            .Setup(repo => repo.GetByIdAsync(carId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Car?)null);

        var service = new CarCatalogService(carRepo.Object, unitOfWork.Object);

        Func<Task> act = () => service.ChangeCarNameAsync(carId, dto);

        await act.Should().ThrowExactlyAsync<KeyNotFoundException>();
        carRepo.Verify(repo => repo.Update(It.IsAny<Car>()), Times.Never);
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Car CreateCar() =>
        new(Guid.NewGuid(), "1HGCM82633A004352", "Toyota", "Camry", 2022, CarCategory.Economy, 80m, 10_000);
}
