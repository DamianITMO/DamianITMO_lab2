using CarRental.Domain.Entities;

namespace CarRental.Application.Abstractions.UseCases;

public interface IRentalPricingService
{
    decimal CalculateBasePrice(Car car, DateOnly startDate, DateOnly endDate);

    Task<decimal> CalculateLateFeeAsync(Car car, DateOnly plannedReturnDate, DateOnly actualReturnDate, CancellationToken cancellationToken = default);

    decimal CalculateTotalPrice(decimal basePrice, decimal lateFee, decimal damageFee);
}
