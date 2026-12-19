using CarRental.Application.Abstractions.Repositories;
using CarRental.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Infrastructure.Persistence.Repositories;

public class SystemSettingsRepository : ISystemSettingsRepository
{
    private readonly ApplicationDbContext _context;

    public SystemSettingsRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SystemSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        SystemSettings? settings = await _context.SystemSettings
            .FirstOrDefaultAsync(item => item.Id == SystemSettings.DefaultId, cancellationToken);

        if (settings is null)
        {
            settings = SystemSettings.CreateDefault();
            _context.SystemSettings.Add(settings);
        }

        return settings;
    }

    public void Update(SystemSettings settings) => _context.SystemSettings.Update(settings);
}
