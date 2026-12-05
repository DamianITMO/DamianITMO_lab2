using CarRental.Domain.Enums;

namespace CarRental.Domain.Entities;

public class RentalRequest
{
    private User? _user;

    private Car? _car;

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public User User
    {
        get => _user ?? throw new InvalidOperationException("User is not initialized.");
        private set => _user = value;
    }

    public Guid CarId { get; private set; }

    public Car Car
    {
        get => _car ?? throw new InvalidOperationException("Car is not initialized.");
        private set => _car = value;
    }

    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    public RentalRequestStatus Status { get; private set; }

    public string? ManagerComment { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public RentalContract? Contract { get; private set; }

    public RentalRequest(Guid id, Guid userId, Guid carId, DateOnly startDate, DateOnly endDate)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Rental request id must not be empty.", nameof(id));

        if (userId == Guid.Empty)
            throw new ArgumentException("User id must not be empty.", nameof(userId));

        if (carId == Guid.Empty)
            throw new ArgumentException("Car id must not be empty.", nameof(carId));

        var today = DateOnly.FromDateTime(DateTime.Today);

        if (startDate < today)
            throw new ArgumentException("Start date must not be in the past.", nameof(startDate));

        if (endDate <= startDate)
            throw new ArgumentException("End date must be after start date.", nameof(endDate));

        Id = id;
        UserId = userId;
        CarId = carId;
        StartDate = startDate;
        EndDate = endDate;
        Status = RentalRequestStatus.Pending;
        CreatedAt = DateTime.UtcNow;
    }

    public void Approve()
    {
        if (Status != RentalRequestStatus.Pending)
            throw new InvalidOperationException("Only pending rental requests can be approved.");

        Status = RentalRequestStatus.Approved;
    }

    public void Reject(string comment)
    {
        if (Status != RentalRequestStatus.Pending)
            throw new InvalidOperationException("Only pending rental requests can be rejected.");

        if (string.IsNullOrWhiteSpace(comment))
            throw new ArgumentException("Reject comment must not be empty.", nameof(comment));

        ManagerComment = comment.Trim();
        Status = RentalRequestStatus.Rejected;
    }

    public void Complete()
    {
        if (Status != RentalRequestStatus.Approved)
            throw new InvalidOperationException("Only approved rental requests can be completed.");

        Status = RentalRequestStatus.Completed;
    }

    private RentalRequest() { }
}
