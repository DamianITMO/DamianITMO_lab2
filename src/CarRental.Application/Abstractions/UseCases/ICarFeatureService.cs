using CarRental.Application.DTOs;

namespace CarRental.Application.Abstractions.UseCases;

public interface ICarFeatureService
{
    Task<IReadOnlyList<CarFeatureDto>> GetByCarIdAsync(Guid carId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CarFeatureDto>> GetDeletedByCarIdAsync(Guid carId, CancellationToken cancellationToken = default);

    Task<CarFeatureDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CarFeatureDto> CreateAsync(CreateCarFeatureDto dto, CancellationToken cancellationToken = default);

    Task<CarFeatureDto> UpdateAsync(Guid id, UpdateCarFeatureDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft delete: помечает запись IsDeleted = true, DeletedAt = UtcNow.
    /// </summary>
    Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Восстановление после soft delete.
    /// </summary>
    Task<CarFeatureDto> RestoreAsync(Guid id, CancellationToken cancellationToken = default);
}
