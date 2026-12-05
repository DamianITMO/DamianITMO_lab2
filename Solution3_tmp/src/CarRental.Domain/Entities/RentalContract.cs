namespace CarRental.Domain.Entities;

public class RentalContract
{
    private RentalRequest? _rentalRequest;

    public Guid Id { get; private set; }

    public Guid RentalRequestId { get; private set; }

    public RentalRequest RentalRequest
    {
        get => _rentalRequest ?? throw new InvalidOperationException("Rental request is not initialized.");
        private set => _rentalRequest = value;
    }

    public decimal BasePrice { get; private set; }

    public DateOnly? ActualReturnDate { get; private set; }

    public decimal LateFee { get; private set; }

    public decimal DamageFee { get; private set; }

    public decimal TotalPrice { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public RentalContract(Guid id, Guid rentalRequestId, decimal basePrice)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Rental contract id must not be empty.", nameof(id));

        if (rentalRequestId == Guid.Empty)
            throw new ArgumentException("Rental request id must not be empty.", nameof(rentalRequestId));

        if (basePrice < 0)
            throw new ArgumentOutOfRangeException(nameof(basePrice), "Base price must not be negative.");

        Id = id;
        RentalRequestId = rentalRequestId;
        BasePrice = basePrice;
        TotalPrice = basePrice;
        CreatedAt = DateTime.UtcNow;
    }

    public void Complete(DateOnly actualReturnDate, decimal lateFee, decimal damageFee)
    {
        if (ActualReturnDate is not null)
            throw new InvalidOperationException("Rental contract is already completed.");

        if (lateFee < 0)
            throw new ArgumentOutOfRangeException(nameof(lateFee), "Late fee must not be negative.");

        if (damageFee < 0)
            throw new ArgumentOutOfRangeException(nameof(damageFee), "Damage fee must not be negative.");

        ActualReturnDate = actualReturnDate;
        LateFee = lateFee;
        DamageFee = damageFee;
        TotalPrice = BasePrice + LateFee + DamageFee;
    }

    private RentalContract() { }
}
