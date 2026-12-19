using CarRental.Domain.Enums;
using CarRental.Domain.ValueObjects;

namespace CarRental.Domain.Entities;

public class Car
{
    private readonly List<RentalRequest> _rentalRequests = new();

    private Vin? _vin;

    public Guid Id { get; private set; }

    public Vin Vin
    {
        get => _vin ?? throw new InvalidOperationException("VIN is not initialized.");
        private set => _vin = value;
    }

    public string Make { get; private set; } = string.Empty;

    public string Model { get; private set; } = string.Empty;

    public int Year { get; private set; }

    public CarCategory Category { get; private set; }

    public CarStatus Status { get; private set; }

    public decimal DailyRate { get; private set; }

    public int Mileage { get; private set; }

    public IReadOnlyCollection<RentalRequest> RentalRequests => _rentalRequests.AsReadOnly();

    public Car(
        Guid id,
        string vin,
        string make,
        string model,
        int year,
        CarCategory category,
        decimal dailyRate,
        int mileage)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Car id must not be empty.", nameof(id));

        if (string.IsNullOrWhiteSpace(make))
            throw new ArgumentException("Make must not be empty.", nameof(make));

        if (make.Trim().Length > 8)
            throw new ArgumentException("Make must not be longer than 8 characters.", nameof(make));

        if (string.IsNullOrWhiteSpace(model))
            throw new ArgumentException("Model must not be empty.", nameof(model));

        if (model.Trim().Length > 8)
            throw new ArgumentException("Model must not be longer than 8 characters.", nameof(model));

        if (year < 1900)
            throw new ArgumentOutOfRangeException(nameof(year), "Year must be greater than or equal to 1900.");

        if (dailyRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(dailyRate), "Daily rate must be greater than zero.");

        if (mileage < 0)
            throw new ArgumentOutOfRangeException(nameof(mileage), "Mileage must not be negative.");

        Id = id;
        Vin = Vin.Create(vin);
        Make = make.Trim();
        Model = model.Trim();
        Year = year;
        Category = category;
        DailyRate = dailyRate;
        Mileage = mileage;
        Status = CarStatus.Available;
    }

    public void Rent()
    {
        if (Status != CarStatus.Available)
            throw new InvalidOperationException("Only available cars can be rented.");

        Status = CarStatus.Rented;
    }

    public void Complete()
    {
        if (Status != CarStatus.Rented)
            throw new InvalidOperationException("Only rented cars can be completed.");

        Status = CarStatus.Available;
    }

    public void SendToMaintenance()
    {
        if (Status != CarStatus.Available)
            throw new InvalidOperationException("Only available cars can be sent to maintenance.");

        Status = CarStatus.UnderMaintenance;
    }

    public void ReturnFromMaintenance()
    {
        if (Status != CarStatus.UnderMaintenance)
            throw new InvalidOperationException("Only cars under maintenance can be returned.");

        Status = CarStatus.Available;
    }

    public void ChangeName(string make, string model)
    {
        if (string.IsNullOrWhiteSpace(make))
            throw new ArgumentException("Make must not be empty.", nameof(make));

        if (make.Trim().Length > 8)
            throw new ArgumentException("Make must not be longer than 8 characters.", nameof(make));

        if (string.IsNullOrWhiteSpace(model))
            throw new ArgumentException("Model must not be empty.", nameof(model));

        if (model.Trim().Length > 8)
            throw new ArgumentException("Model must not be longer than 8 characters.", nameof(model));

        Make = make.Trim();
        Model = model.Trim();
    }

    private Car() { }
}
