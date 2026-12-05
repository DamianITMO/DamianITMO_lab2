using CarRental.Domain.Entities;
using CarRental.Domain.Enums;

namespace CarRental.Application.Abstractions.Repositories;

public interface ICarRepository
{
    /// <summary>
    /// Returns a non-deleted car by id, or null if not found / deleted.
    /// </summary>
    Task<Car?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a car by id including soft-deleted ones.
    /// </summary>
    Task<Car?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Car?> GetByVinAsync(string vin, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Car> Items, int TotalCount)> GetPagedAsync(
        CarStatus? status,
        CarCategory? category,
        decimal? minPricePerDay,
        decimal? maxPricePerDay,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByVinAsync(string vin, CancellationToken cancellationToken = default);

    void Add(Car car);

    void Update(Car car);
}
