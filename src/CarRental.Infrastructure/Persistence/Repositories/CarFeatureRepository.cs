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
        CancellationToken cancellationToken = default) =>
        await _context.CarFeatures
            .AsNoTracking()
            .Where(feature => feature.CarId == carId)
            .OrderBy(feature => feature.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CarFeature>> GetDeletedByCarIdAsync(
        Guid carId,
        CancellationToken cancellationToken = default) =>
        await _context.CarFeatures
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(feature => feature.CarId == carId && feature.IsDeleted)
            .OrderByDescending(feature => feature.DeletedAt)
            .ToListAsync(cancellationToken);

    public void Add(CarFeature feature) =>
        _context.CarFeatures.Add(feature);

    public void SoftDelete(CarFeature feature) =>
        feature.SoftDelete();
}
