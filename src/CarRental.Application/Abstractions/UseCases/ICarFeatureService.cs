using CarRental.Application.Common;
using CarRental.Application.DTOs;

namespace CarRental.Application.Abstractions.UseCases;

public interface ICarFeatureService
{
    Task<PagedResult<CarFeatureDto>> GetFeaturesAsync(
        Guid? carId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CarFeatureDto>> GetByCarIdAsync(
        Guid carId,
        CancellationToken cancellationToken = default);

    Task<CarFeatureDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CarFeatureDto> CreateAsync(
        CreateCarFeatureDto dto,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Guid id,
        UpdateCarFeatureDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft delete: помечает запись как удалённую (IsDeleted / DeletedAt).
    /// </summary>
    Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Восстановление после soft delete.
    /// </summary>
    Task RestoreAsync(Guid id, CancellationToken cancellationToken = default);
}
