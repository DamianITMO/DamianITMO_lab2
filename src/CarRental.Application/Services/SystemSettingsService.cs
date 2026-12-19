using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.DTOs;
using CarRental.Domain.Entities;

namespace CarRental.Application.Services;

public class SystemSettingsService : ISystemSettingsService
{
    private readonly ISystemSettingsRepository _settingsRepository;
    private readonly IUnitOfWork _uow;

    public SystemSettingsService(ISystemSettingsRepository settingsRepository, IUnitOfWork uow)
    {
        _settingsRepository = settingsRepository;
        _uow = uow;
    }

    public async Task<FineMultiplierDto> GetFineMultiplierAsync(CancellationToken cancellationToken = default)
    {
        SystemSettings settings = await _settingsRepository.GetAsync(cancellationToken);
        return new FineMultiplierDto(settings.FineMultiplier);
    }

    public async Task<FineMultiplierDto> UpdateFineMultiplierAsync(UpdateFineMultiplierDto dto, CancellationToken cancellationToken = default)
    {
        SystemSettings settings = await _settingsRepository.GetAsync(cancellationToken);
        settings.SetFineMultiplier(dto.Multiplier);
        _settingsRepository.Update(settings);
        await _uow.SaveChangesAsync(cancellationToken);
        return new FineMultiplierDto(settings.FineMultiplier);
    }
}
