using CarRental.Application.Abstractions.Repositories;
using CarRental.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Infrastructure.Persistence.Repositories;

public class CarFeatureRepository : ICarFeatureRepository
{
    private readonly ApplicationDbContext _context;

    public CarFeatureRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CarFeature?> GetByIdAsync(
        Guid id,
        bool includeDeleted = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<CarFeature> query = _context.CarFeatures;

        if (includeDeleted)
            query = query.IgnoreQueryFilters();

        return await query.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<CarFeature>> GetByCarIdAsync(
        Guid carId,
        CancellationToken cancellationToken = default)
    {
        // Global query filter excludes IsDeleted == true
        return await _context.CarFeatures
            .AsNoTracking()
            .Where(f => f.CarId == carId)
            .OrderBy(f => f.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<CarFeature> Items, int TotalCount)> GetPagedAsync(
        Guid? carId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<CarFeature> query = _context.CarFeatures.AsNoTracking();

        if (carId is not null)
            query = query.Where(f => f.CarId == carId);

        int totalCount = await query.CountAsync(cancellationToken);

        List<CarFeature> items = await query
            .OrderBy(f => f.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void Add(CarFeature feature)
    {
        _context.CarFeatures.Add(feature);
    }

    public void Update(CarFeature feature)
    {
        _context.CarFeatures.Update(feature);
    }
}
