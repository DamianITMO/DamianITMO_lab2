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

    public Task<CarFeature?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.CarFeatures
            .FirstOrDefaultAsync(feature => feature.Id == id, cancellationToken);

    public Task<CarFeature?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.CarFeatures
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(feature => feature.Id == id, cancellationToken);

    public async Task<IReadOnlyList<CarFeature>> GetByCarIdAsync(
        Guid carId,
        CancellationToken cancellationToken = default)
    {
        return await _context.CarFeatures
            .AsNoTracking()
            .Where(feature => feature.CarId == carId)
            .OrderBy(feature => feature.Name)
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
            query = query.Where(feature => feature.CarId == carId);

        int totalCount = await query.CountAsync(cancellationToken);

        List<CarFeature> items = await query
            .OrderBy(feature => feature.Name)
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
