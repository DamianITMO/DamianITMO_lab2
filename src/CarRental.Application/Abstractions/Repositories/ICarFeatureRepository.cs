using CarRental.Domain.Entities;

namespace CarRental.Application.Abstractions.Repositories;

public interface ICarFeatureRepository
{
    /// <summary>
    /// Получить по Id с учётом global query filter (удалённые не возвращаются).
    /// </summary>
    Task<CarFeature?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить по Id включая soft-deleted (для restore).
    /// </summary>
    Task<CarFeature?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Список особенностей автомобиля (только не удалённые).
    /// </summary>
    Task<IReadOnlyList<CarFeature>> GetByCarIdAsync(Guid carId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Постраничный список (только не удалённые).
    /// </summary>
    Task<(IReadOnlyList<CarFeature> Items, int TotalCount)> GetPagedAsync(
        Guid? carId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    void Add(CarFeature feature);

    void Update(CarFeature feature);
}
