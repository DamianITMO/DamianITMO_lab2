using CarRental.Domain.Entities;

namespace CarRental.Application.Abstractions.Repositories;

public interface ICarFeatureRepository
{
    /// <summary>
    /// Получить по Id. По умолчанию исключает soft-deleted записи.
    /// </summary>
    Task<CarFeature?> GetByIdAsync(Guid id, bool includeDeleted = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Список активных (не удалённых) особенностей для автомобиля.
    /// </summary>
    Task<IReadOnlyList<CarFeature>> GetByCarIdAsync(Guid carId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Постраничный список активных особенностей (опционально по CarId).
    /// </summary>
    Task<(IReadOnlyList<CarFeature> Items, int TotalCount)> GetPagedAsync(
        Guid? carId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    void Add(CarFeature feature);

    void Update(CarFeature feature);
}
