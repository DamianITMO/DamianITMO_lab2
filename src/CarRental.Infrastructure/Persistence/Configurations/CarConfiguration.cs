using CarRental.Domain.Entities;
using CarRental.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Infrastructure.Persistence.Configurations;

public class CarConfiguration : IEntityTypeConfiguration<Car>
{
    public void Configure(EntityTypeBuilder<Car> builder)
    {
        builder.ToTable("cars");

        builder.HasKey(car => car.Id);

        builder.Property(car => car.Id).ValueGeneratedNever();

        builder.Property(car => car.Vin)
            .HasConversion(vin => vin.Value, value => Vin.Create(value))
            .HasMaxLength(17)
            .IsRequired();

        builder.HasIndex(car => car.Vin).IsUnique();

        builder.Property(car => car.Make)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(car => car.Model)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(car => car.Category)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(car => car.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(car => car.DailyRate)
            .HasPrecision(18, 2);

        builder.Property(car => car.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(car => car.DeletedAt);

        builder.HasIndex(car => car.IsDeleted);

        builder.Navigation(car => car.RentalRequests)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
