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
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(feature => feature.Description)
            .HasMaxLength(500);

        builder.Property(feature => feature.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(feature => feature.DeletedAt);

        builder.Property(feature => feature.CreatedAt)
            .IsRequired();

        builder.HasIndex(feature => feature.CarId);

        builder.HasIndex(feature => new { feature.CarId, feature.Name });

        // Soft delete: по умолчанию исключаем удалённые записи из обычных запросов.
        // Для доступа к удалённым использовать IgnoreQueryFilters().
        builder.HasQueryFilter(feature => !feature.IsDeleted);

        builder.HasOne<Car>()
            .WithMany()
            .HasForeignKey(feature => feature.CarId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
