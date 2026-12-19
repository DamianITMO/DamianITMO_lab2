namespace CarRental.Domain.Entities;

public class User
{
    private readonly List<Role> _roles = new();

    private readonly List<RentalRequest> _rentalRequests = new();

    public Guid Id { get; private set; }

    public string Username { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public string FirstName { get; private set; } = string.Empty;

    public string LastName { get; private set; } = string.Empty;

    public DateOnly DateOfBirth { get; private set; }

    public DateOnly LicenseDate { get; private set; }

    public string Email { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the security stamp used to invalidate previously issued JWT tokens when credentials change.
    /// </summary>
    public string SecurityStamp { get; private set; } = string.Empty;

    public IReadOnlyCollection<Role> Roles => _roles.AsReadOnly();

    public IReadOnlyCollection<RentalRequest> RentalRequests => _rentalRequests.AsReadOnly();

    public User(
        Guid id,
        string username,
        string passwordHash,
        string firstName,
        string lastName,
        DateOnly dateOfBirth,
        DateOnly licenseDate,
        string email)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("User id must not be empty.", nameof(id));

        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username must not be empty.", nameof(username));

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash must not be empty.", nameof(passwordHash));

        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name must not be empty.", nameof(firstName));

        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name must not be empty.", nameof(lastName));

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email must not be empty.", nameof(email));

        var today = DateOnly.FromDateTime(DateTime.Today);

        if (dateOfBirth > today)
            throw new ArgumentException("Date of birth must not be in the future.", nameof(dateOfBirth));

        if (licenseDate > today)
            throw new ArgumentException("License date must not be in the future.", nameof(licenseDate));

        if (licenseDate < dateOfBirth)
            throw new ArgumentException("License date must not be before date of birth.", nameof(licenseDate));

        Id = id;
        Username = username.Trim();
        PasswordHash = passwordHash;
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        DateOfBirth = dateOfBirth;
        LicenseDate = licenseDate;
        Email = email.Trim();
        SecurityStamp = GenerateSecurityStamp();
    }

    public int AgeInYears => CalculateCompletedYears(DateOfBirth);

    public int DrivingExperienceYears => CalculateCompletedYears(LicenseDate);

    public void AddRole(Role role)
    {
        ArgumentNullException.ThrowIfNull(role);

        if (_roles.Exists(existingRole => existingRole.Name == role.Name))
            throw new InvalidOperationException($"Role '{role.Name}' is already assigned to user '{Username}'.");

        _roles.Add(role);
    }

    /// <summary>
    /// Changes the password hash and regenerates the security stamp so existing sessions become invalid.
    /// </summary>
    public void ChangePassword(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new ArgumentException("Password hash must not be empty.", nameof(newPasswordHash));

        PasswordHash = newPasswordHash;
        SecurityStamp = GenerateSecurityStamp();
    }

    /// <summary>
    /// Changes the email address.
    /// </summary>
    public void ChangeEmail(string newEmail)
    {
        if (string.IsNullOrWhiteSpace(newEmail))
            throw new ArgumentException("Email must not be empty.", nameof(newEmail));

        Email = newEmail.Trim();
    }

    /// <summary>
    /// Regenerates security stamp (e.g. after sensitive profile changes).
    /// </summary>
    public void RegenerateSecurityStamp()
    {
        SecurityStamp = GenerateSecurityStamp();
    }

    private static string GenerateSecurityStamp() => Guid.NewGuid().ToString("N");

    private static int CalculateCompletedYears(DateOnly date)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        int years = today.Year - date.Year;

        if (today < date.AddYears(years))
            years--;

        return years;
    }

    private User() { }
}
