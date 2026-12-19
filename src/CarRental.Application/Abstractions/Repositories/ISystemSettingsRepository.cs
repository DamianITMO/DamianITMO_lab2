using CarRental.Domain.Entities;

namespace CarRental.Application.Abstractions.Repositories;

public interface ISystemSettingsRepository
{
    Task<SystemSettings> GetAsync(CancellationToken cancellationToken = default);

    void Update(SystemSettings settings);
}
