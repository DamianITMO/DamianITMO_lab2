using CarRental.Application.DTOs;

namespace CarRental.Application.Abstractions.UseCases;

public interface ISystemSettingsService
{
    Task<FineMultiplierDto> GetFineMultiplierAsync(CancellationToken cancellationToken = default);

    Task<FineMultiplierDto> UpdateFineMultiplierAsync(UpdateFineMultiplierDto dto, CancellationToken cancellationToken = default);
}
