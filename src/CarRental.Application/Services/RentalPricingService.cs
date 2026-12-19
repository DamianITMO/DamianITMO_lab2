using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Domain.Entities;
using CarRental.Domain.ValueObjects;

namespace CarRental.Application.Services;

public class RentalPricingService : IRentalPricingService
{
    private readonly ISystemSettingsRepository _settingsRepository;

    public RentalPricingService(ISystemSettingsRepository settingsRepository)
    {
        _settingsRepository = settingsRepository;
    }

    public decimal CalculateBasePrice(Car car, DateOnly startDate, DateOnly endDate) =>
        car.DailyRate * DateRange.Create(startDate, endDate).DurationInDays;

    public async Task<decimal> CalculateLateFeeAsync(
        Car car,
        DateOnly plannedReturnDate,
        DateOnly actualReturnDate,
        CancellationToken cancellationToken = default)
    {
        if (actualReturnDate <= plannedReturnDate)
            return 0;

        int lateDays = actualReturnDate.DayNumber - plannedReturnDate.DayNumber;

        SystemSettings settings = await _settingsRepository.GetAsync(cancellationToken);
        return car.DailyRate * settings.FineMultiplier * lateDays;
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
