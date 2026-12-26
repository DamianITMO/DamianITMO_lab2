using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.Common;
using CarRental.Application.DTOs;
using CarRental.Application.Mappings;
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

    public async Task<PagedResult<CarFeatureDto>> GetFeaturesAsync(
        Guid? carId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        (IReadOnlyList<CarFeature> items, int totalCount) = await _featureRepo.GetPagedAsync(
            carId,
            page,
            pageSize,
            cancellationToken);

        return new PagedResult<CarFeatureDto>(
            items.Select(f => f.ToDto()).ToList(),
            totalCount,
            page,
            pageSize);
    }

    public async Task<IReadOnlyList<CarFeatureDto>> GetByCarIdAsync(
        Guid carId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<CarFeature> features = await _featureRepo.GetByCarIdAsync(carId, cancellationToken);
        return features.Select(f => f.ToDto()).ToList();
    }

    public async Task<CarFeatureDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Без includeDeleted — удалённые не видны в обычных списках/GET
        CarFeature? feature = await _featureRepo.GetByIdAsync(id, includeDeleted: false, cancellationToken);
        return feature?.ToDto();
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

        return feature.ToDto();
    }

    public async Task<CarFeatureDto> UpdateAsync(
        Guid id,
        UpdateCarFeatureDto dto,
        CancellationToken cancellationToken = default)
    {
        CarFeature feature = await _featureRepo.GetByIdAsync(id, includeDeleted: false, cancellationToken)
            ?? throw new KeyNotFoundException($"Car feature '{id}' was not found.");

        feature.Update(dto.Name, dto.Description);

        _featureRepo.Update(feature);
        await _uow.SaveChangesAsync(cancellationToken);

        return feature.ToDto();
    }

    public async Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        CarFeature feature = await _featureRepo.GetByIdAsync(id, includeDeleted: false, cancellationToken)
            ?? throw new KeyNotFoundException($"Car feature '{id}' was not found.");

        feature.SoftDelete();

        _featureRepo.Update(feature);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async Task<CarFeatureDto> RestoreAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Нужно видеть удалённую запись
        CarFeature feature = await _featureRepo.GetByIdAsync(id, includeDeleted: true, cancellationToken)
            ?? throw new KeyNotFoundException($"Car feature '{id}' was not found.");

        feature.Restore();

        _featureRepo.Update(feature);
        await _uow.SaveChangesAsync(cancellationToken);

        return feature.ToDto();
    }
}
