using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.DTOs;
using CarRental.Domain.Entities;

namespace CarRental.Application.Services;

public class CarFeatureService : ICarFeatureService
{
    private readonly ICarFeatureRepository _featureRepo;
    private readonly ICarRepository _carRepo;
    private readonly IUnitOfWork _uow;

    public CarFeatureService(
        ICarFeatureRepository featureRepo,
        ICarRepository carRepo,
        IUnitOfWork uow)
    {
        _featureRepo = featureRepo;
        _carRepo = carRepo;
        _uow = uow;
    }

    public async Task<IReadOnlyList<CarFeatureDto>> GetByCarIdAsync(
        Guid carId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<CarFeature> features = await _featureRepo.GetByCarIdAsync(carId, cancellationToken);
        return features.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<CarFeatureDto>> GetDeletedByCarIdAsync(
        Guid carId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<CarFeature> features = await _featureRepo.GetDeletedByCarIdAsync(carId, cancellationToken);
        return features.Select(ToDto).ToList();
    }

    public async Task<CarFeatureDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        CarFeature? feature = await _featureRepo.GetByIdAsync(id, cancellationToken);
        return feature is null ? null : ToDto(feature);
    }

    public async Task<CarFeatureDto> CreateAsync(
        CreateCarFeatureDto dto,
        CancellationToken cancellationToken = default)
    {
        _ = await _carRepo.GetByIdAsync(dto.CarId, cancellationToken)
            ?? throw new KeyNotFoundException($"Car '{dto.CarId}' was not found.");

        var feature = new CarFeature(
            Guid.NewGuid(),
            dto.CarId,
            dto.Name,
            dto.Description);

        _featureRepo.Add(feature);
        await _uow.SaveChangesAsync(cancellationToken);

        return ToDto(feature);
    }

    public async Task<CarFeatureDto> UpdateAsync(
        Guid id,
        UpdateCarFeatureDto dto,
        CancellationToken cancellationToken = default)
    {
        CarFeature feature = await _featureRepo.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"Car feature '{id}' was not found.");

        feature.Update(dto.Name, dto.Description);
        await _uow.SaveChangesAsync(cancellationToken);

        return ToDto(feature);
    }

    public async Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        CarFeature feature = await _featureRepo.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"Car feature '{id}' was not found.");

        _featureRepo.SoftDelete(feature);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async Task<CarFeatureDto> RestoreAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Нужен доступ к soft-deleted записи — IgnoreQueryFilters внутри репозитория.
        CarFeature feature = await _featureRepo.GetByIdIncludingDeletedAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"Car feature '{id}' was not found.");

        feature.Restore();
        await _uow.SaveChangesAsync(cancellationToken);

        return ToDto(feature);
    }

    private static CarFeatureDto ToDto(CarFeature feature) =>
        new(
            feature.Id,
            feature.CarId,
            feature.Name,
            feature.Description,
            feature.IsDeleted,
            feature.DeletedAt,
            feature.CreatedAt);
}
