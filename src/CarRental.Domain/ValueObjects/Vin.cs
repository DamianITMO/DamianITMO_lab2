namespace CarRental.Domain.ValueObjects;

public sealed class Vin : IEquatable<Vin>
{
    private const int VinLength = 17;

    public string Value { get; }

    public static Vin Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("VIN must not be empty.", nameof(value));

        string normalizedValue = value.Trim().ToUpperInvariant();

        if (normalizedValue.Length != VinLength)
            throw new ArgumentException("VIN must contain exactly 17 characters.", nameof(value));

        foreach (char character in normalizedValue)
        {
            bool isLetter = character is >= 'A' and <= 'Z';
            bool isDigit = character is >= '0' and <= '9';

            if ((!isLetter && !isDigit) || character is 'I' or 'O' or 'Q')
                throw new ArgumentException("VIN contains invalid characters.", nameof(value));
        }

        return new Vin(normalizedValue);
    }

    public bool Equals(Vin? other) =>
        other is not null && Value == other.Value;

    public override bool Equals(object? obj) =>
        obj is Vin other && Equals(other);

    public override int GetHashCode() =>
        Value.GetHashCode(StringComparison.Ordinal);

    public override string ToString() => Value;

    private Vin(string value)
    {
        Value = value;
    }
}
