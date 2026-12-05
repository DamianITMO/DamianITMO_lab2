using CarRental.Application.Abstractions.Repositories;
using CarRental.Domain.Entities;
using CarRental.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Infrastructure.Persistence.Repositories;

public class RentalRequestRepository : IRentalRequestRepository
{
    private readonly ApplicationDbContext _context;

    public RentalRequestRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<RentalRequest?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.RentalRequests
            .Include(request => request.User)
            .ThenInclude(user => user.Roles)
            .Include(request => request.Car)
            .Include(request => request.Contract)
            .FirstOrDefaultAsync(request => request.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<RentalRequest> Items, int TotalCount)> GetPagedAsync(
        Guid? userId,
        RentalRequestStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<RentalRequest> query = _context.RentalRequests
            .AsNoTracking()
            .Include(request => request.User)
            .Include(request => request.Car);

        if (userId is not null)
            query = query.Where(request => request.UserId == userId);

        if (status is not null)
            query = query.Where(request => request.Status == status);

        int totalCount = await query.CountAsync(cancellationToken);
        List<RentalRequest> items = await query
            .OrderByDescending(request => request.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<bool> HasOverlappingRequestsAsync(
        Guid carId,
        DateOnly startDate,
        DateOnly endDate,
        Guid? excludeRequestId = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<RentalRequest> query = _context.RentalRequests
            .Where(request => request.CarId == carId)
            .Where(request => request.Status == RentalRequestStatus.Pending
                || request.Status == RentalRequestStatus.Approved)
            .Where(request => request.StartDate < endDate && startDate < request.EndDate);

        if (excludeRequestId is not null)
            query = query.Where(request => request.Id != excludeRequestId);

        return query.AnyAsync(cancellationToken);
    }

    public void Add(RentalRequest request)
    {
        _context.RentalRequests.Add(request);
    }

    public void Update(RentalRequest request)
    {
        _context.RentalRequests.Update(request);
    }
}
