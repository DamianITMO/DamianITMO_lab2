using CarRental.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Infrastructure.Persistence.Configurations;

public class CarFeatureConfiguration : IEntityTypeConfiguration<CarFeature>
{
    public void Configure(EntityTypeBuilder<CarFeature> builder)
    {
        builder.ToTable("car_features");

        builder.HasKey(feature => feature.Id);

        builder.Property(feature => feature.Id).ValueGeneratedNever();

        builder.Property(feature => feature.CarId).IsRequired();

        builder.Property(feature => feature.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(feature => feature.Description)
            .HasMaxLength(1000);

        builder.Property(feature => feature.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(feature => feature.DeletedAt);

        builder.Property(feature => feature.CreatedAt)
            .IsRequired();

        builder.HasIndex(feature => feature.CarId);
        builder.HasIndex(feature => feature.IsDeleted);

        // Soft delete: обычные запросы не возвращают удалённые записи.
        builder.HasQueryFilter(feature => !feature.IsDeleted);

        builder.HasOne<Car>()
            .WithMany()
            .HasForeignKey(feature => feature.CarId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
