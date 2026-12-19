namespace CarRental.Domain.Entities;

public class SystemSettings
{
    public static Guid DefaultId { get; } = Guid.Parse("00000000-0000-0000-0000-000000000001");

    public Guid Id { get; private set; }

    public decimal FineMultiplier { get; private set; }

    public SystemSettings(Guid id, decimal fineMultiplier)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Settings id must not be empty.", nameof(id));

        ValidateMultiplier(fineMultiplier);

        Id = id;
        FineMultiplier = fineMultiplier;
    }

    public static SystemSettings CreateDefault() => new(DefaultId, 1.5m);

    public void SetFineMultiplier(decimal multiplier)
    {
        ValidateMultiplier(multiplier);
        FineMultiplier = multiplier;
    }

    private static void ValidateMultiplier(decimal multiplier)
    {
        if (multiplier < 1m || multiplier > 2m)
            throw new ArgumentOutOfRangeException(nameof(multiplier), "Fine multiplier must be between 1 and 2 inclusive.");
    }

    private SystemSettings() { }
}
