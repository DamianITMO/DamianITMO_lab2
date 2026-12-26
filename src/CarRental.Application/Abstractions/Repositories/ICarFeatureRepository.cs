using CarRental.Domain.Entities;

namespace CarRental.Application.Abstractions.Repositories;

public interface ICarFeatureRepository
{
    /// <summary>
    /// Получить активную (не удалённую) особенность по Id.
    /// Учитывает глобальный query filter.
    /// </summary>
    Task<CarFeature?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить особенность по Id, включая soft-deleted (IgnoreQueryFilters).
    /// Нужно для операции Restore.
    /// </summary>
    Task<CarFeature?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Список активных особенностей автомобиля (без soft-deleted).
    /// </summary>
    Task<IReadOnlyList<CarFeature>> GetByCarIdAsync(Guid carId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Список soft-deleted особенностей автомобиля.
    /// </summary>
    Task<IReadOnlyList<CarFeature>> GetDeletedByCarIdAsync(Guid carId, CancellationToken cancellationToken = default);

    void Add(CarFeature feature);

    /// <summary>
    /// Soft delete через доменный метод; физическое удаление не выполняется.
    /// </summary>
    void SoftDelete(CarFeature feature);
}
