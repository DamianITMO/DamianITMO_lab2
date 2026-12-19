using CarRental.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Infrastructure.Persistence.Configurations;

public class SystemSettingsConfiguration : IEntityTypeConfiguration<SystemSettings>
{
    public void Configure(EntityTypeBuilder<SystemSettings> builder)
    {
        builder.ToTable("system_settings");

        builder.HasKey(settings => settings.Id);

        builder.Property(settings => settings.Id).ValueGeneratedNever();

        builder.Property(settings => settings.FineMultiplier)
            .HasPrecision(4, 2)
            .IsRequired();

        builder.HasData(SystemSettings.CreateDefault());
    }
}
