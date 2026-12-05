using CarRental.Application.Abstractions.UseCases;
using CarRental.Domain.Entities;
using CarRental.Domain.ValueObjects;

namespace CarRental.Application.Services;

public class RentalPricingService : IRentalPricingService
{
    public decimal CalculateBasePrice(Car car, DateOnly startDate, DateOnly endDate) =>
        car.DailyRate * DateRange.Create(startDate, endDate).DurationInDays;

    public decimal CalculateLateFee(Car car, DateOnly plannedReturnDate, DateOnly actualReturnDate)
    {
        if (actualReturnDate <= plannedReturnDate)
            return 0;

        int lateDays = actualReturnDate.DayNumber - plannedReturnDate.DayNumber;

        return car.DailyRate * 1.5m * lateDays;
    }

    public decimal CalculateTotalPrice(decimal basePrice, decimal lateFee, decimal damageFee)
    {
        if (basePrice < 0)
            throw new ArgumentOutOfRangeException(nameof(basePrice), "Base price must not be negative.");

        if (lateFee < 0)
            throw new ArgumentOutOfRangeException(nameof(lateFee), "Late fee must not be negative.");

        if (damageFee < 0)
            throw new ArgumentOutOfRangeException(nameof(damageFee), "Damage fee must not be negative.");

        return basePrice + lateFee + damageFee;
    }
}
