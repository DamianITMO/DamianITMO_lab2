using CarRental.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Infrastructure.Persistence.Configurations;

public class RentalContractConfiguration : IEntityTypeConfiguration<RentalContract>
{
    public void Configure(EntityTypeBuilder<RentalContract> builder)
    {
        builder.ToTable("rental_contracts");

        builder.HasKey(contract => contract.Id);

        builder.Property(contract => contract.Id).ValueGeneratedNever();

        builder.Property(contract => contract.BasePrice).HasPrecision(18, 2);
        builder.Property(contract => contract.LateFee).HasPrecision(18, 2);
        builder.Property(contract => contract.DamageFee).HasPrecision(18, 2);
        builder.Property(contract => contract.TotalPrice).HasPrecision(18, 2);

        builder.HasOne(contract => contract.RentalRequest)
            .WithOne(request => request.Contract)
            .HasForeignKey<RentalContract>(contract => contract.RentalRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(contract => contract.RentalRequestId).IsUnique();
    }
}
