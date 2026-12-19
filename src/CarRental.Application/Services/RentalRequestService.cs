using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.Common;
using CarRental.Application.DTOs;
using CarRental.Application.Mappings;
using CarRental.Domain.Entities;
using CarRental.Domain.Enums;
using CarRental.Domain.Exceptions;

namespace CarRental.Application.Services;

public class RentalRequestService : IRentalRequestService
{
    private readonly IRentalRequestRepository _requestRepo;

    private readonly IRentalContractRepository _contractRepo;

    private readonly ICarRepository _carRepo;

    private readonly IUserRepository _userRepo;

    private readonly IUnitOfWork _uow;

    private readonly IRentalEligibilityService _eligibility;

    private readonly IRentalPricingService _pricing;

    public RentalRequestService(
        IRentalRequestRepository requestRepo,
        IRentalContractRepository contractRepo,
        ICarRepository carRepo,
        IUserRepository userRepo,
        IUnitOfWork uow,
        IRentalEligibilityService eligibility,
        IRentalPricingService pricing)
    {
        _requestRepo = requestRepo;
        _contractRepo = contractRepo;
        _carRepo = carRepo;
        _userRepo = userRepo;
        _uow = uow;
        _eligibility = eligibility;
        _pricing = pricing;
    }

    public async Task<RentalRequestDto> CreateRequestAsync(
        CreateRentalRequestDto dto,
        Guid clientId,
        CancellationToken cancellationToken = default)
    {
        User user = await _userRepo.GetByIdWithRolesAsync(clientId, cancellationToken)
            ?? throw new KeyNotFoundException($"User '{clientId}' was not found.");

        Car car = await _carRepo.GetByIdAsync(dto.CarId, cancellationToken)
            ?? throw new KeyNotFoundException($"Car '{dto.CarId}' was not found.");

        if (car.Status != CarStatus.Available)
            throw new CarNotAvailableException(car.Id);

        if (await _requestRepo.HasOverlappingRequestsAsync(car.Id, dto.StartDate, dto.EndDate, null, cancellationToken))
            throw new CarNotAvailableException(car.Id);

        _eligibility.EnsureEligible(user, car.Category);

        var request = new RentalRequest(Guid.NewGuid(), user.Id, car.Id, dto.StartDate, dto.EndDate);
        _requestRepo.Add(request);

        if (ShouldApproveAutomatically(user))
        {
            request.Approve();
            car.Rent();

            decimal basePrice = _pricing.CalculateBasePrice(car, request.StartDate, request.EndDate);
            var contract = new RentalContract(Guid.NewGuid(), request.Id, basePrice);

            _contractRepo.Add(contract);
            _carRepo.Update(car);
            _requestRepo.Update(request);
        }

        await _uow.SaveChangesAsync(cancellationToken);

        RentalRequest loadedRequest = await _requestRepo.GetByIdWithDetailsAsync(request.Id, cancellationToken)
            ?? request;

        return loadedRequest.ToDto();
    }

    public async Task<PagedResult<RentalRequestDto>> GetRequestsAsync(
        Guid currentUserId,
        bool isManager,
        RentalRequestStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        int normalizedPage = Math.Max(1, page);
        int normalizedPageSize = Math.Clamp(pageSize, 1, 100);
        Guid? userId = isManager ? null : currentUserId;

        (IReadOnlyList<RentalRequest> requests, int totalCount) = await _requestRepo.GetPagedAsync(
            userId,
            status,
            normalizedPage,
            normalizedPageSize,
            cancellationToken);

        return new PagedResult<RentalRequestDto>(
            requests.Select(request => request.ToDto()).ToList(),
            totalCount,
            normalizedPage,
            normalizedPageSize);
    }

    public async Task<RentalContractDto> ApproveRequestAsync(
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        RentalRequest request = await _requestRepo.GetByIdWithDetailsAsync(requestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Rental request '{requestId}' was not found.");

        RentalContract? existingContract = await _contractRepo.GetByRentalRequestIdAsync(requestId, cancellationToken);

        if (existingContract is not null)
            return existingContract.ToDto();

        request.Approve();

        if (request.Car.Status == CarStatus.Available)
            request.Car.Rent();

        decimal basePrice = _pricing.CalculateBasePrice(request.Car, request.StartDate, request.EndDate);
        var contract = new RentalContract(Guid.NewGuid(), request.Id, basePrice);

        _contractRepo.Add(contract);
        _requestRepo.Update(request);
        _carRepo.Update(request.Car);
        await _uow.SaveChangesAsync(cancellationToken);

        return contract.ToDto();
    }

    public async Task RejectRequestAsync(
        Guid requestId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        RentalRequest request = await _requestRepo.GetByIdWithDetailsAsync(requestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Rental request '{requestId}' was not found.");

        request.Reject(reason);
        _requestRepo.Update(request);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async Task<RentalContractDto> CompleteRentalAsync(
        Guid requestId,
        CompleteRentalDto dto,
        CancellationToken cancellationToken = default)
    {
        RentalRequest request = await _requestRepo.GetByIdWithDetailsAsync(requestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Rental request '{requestId}' was not found.");

        RentalContract contract = await _contractRepo.GetByRentalRequestIdAsync(requestId, cancellationToken)
            ?? throw new InvalidOperationException("Rental contract was not created.");

        decimal lateFee = await _pricing.CalculateLateFeeAsync(request.Car, request.EndDate, dto.ActualReturnDate, cancellationToken);
        contract.Complete(dto.ActualReturnDate, lateFee, dto.DamageFee);
        request.Complete();

        if (request.Car.Status == CarStatus.Rented)
            request.Car.Complete();

        _contractRepo.Update(contract);
        _requestRepo.Update(request);
        _carRepo.Update(request.Car);
        await _uow.SaveChangesAsync(cancellationToken);

        return contract.ToDto();
    }

    private static bool ShouldApproveAutomatically(User user) =>
        user.Roles.Any(role => role.Name == UserRole.Client)
        && user.Roles.Any(role => role.Name == UserRole.Manager);
}
