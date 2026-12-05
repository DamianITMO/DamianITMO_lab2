using CarRental.Application.Abstractions.Repositories;
using CarRental.Domain.Entities;
using CarRental.Domain.Enums;
using CarRental.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Infrastructure.Persistence.Repositories;

public class CarRepository : ICarRepository
{
    private readonly ApplicationDbContext _context;

    public CarRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Car?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Cars.FirstOrDefaultAsync(car => car.Id == id && !car.IsDeleted, cancellationToken);

    public Task<Car?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Cars.FirstOrDefaultAsync(car => car.Id == id, cancellationToken);

    public Task<Car?> GetByVinAsync(string vin, CancellationToken cancellationToken = default)
    {
        var normalizedVin = Vin.Create(vin);

        return _context.Cars.FirstOrDefaultAsync(
            car => car.Vin == normalizedVin && !car.IsDeleted,
            cancellationToken);
    }

    public async Task<(IReadOnlyList<Car> Items, int TotalCount)> GetPagedAsync(
        CarStatus? status,
        CarCategory? category,
        decimal? minPricePerDay,
        decimal? maxPricePerDay,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Car> query = _context.Cars.AsNoTracking().Where(car => !car.IsDeleted);

        if (status is not null)
            query = query.Where(car => car.Status == status);

        if (category is not null)
            query = query.Where(car => car.Category == category);

        if (minPricePerDay is not null)
            query = query.Where(car => car.DailyRate >= minPricePerDay);

        if (maxPricePerDay is not null)
            query = query.Where(car => car.DailyRate <= maxPricePerDay);

        int totalCount = await query.CountAsync(cancellationToken);
        List<Car> items = await query
            .OrderBy(car => car.Make)
            .ThenBy(car => car.Model)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> ExistsByVinAsync(string vin, CancellationToken cancellationToken = default)
    {
        var normalizedVin = Vin.Create(vin);

        // VIN must remain unique even among soft-deleted cars
        return await _context.Cars.AnyAsync(car => car.Vin == normalizedVin, cancellationToken);
    }

    public void Add(Car car)
    {
        _context.Cars.Add(car);
    }

    public void Update(Car car)
    {
        _context.Cars.Update(car);
    }
}
