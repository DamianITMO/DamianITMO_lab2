using CarRental.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Infrastructure.Persistence.Configurations;

public class RentalRequestConfiguration : IEntityTypeConfiguration<RentalRequest>
{
    public void Configure(EntityTypeBuilder<RentalRequest> builder)
    {
        builder.ToTable("rental_requests");

        builder.HasKey(request => request.Id);

        builder.Property(request => request.Id).ValueGeneratedNever();

        builder.Property(request => request.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(request => request.ManagerComment)
            .HasMaxLength(500);

        builder.HasOne(request => request.User)
            .WithMany(user => user.RentalRequests)
            .HasForeignKey(request => request.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(request => request.Car)
            .WithMany(car => car.RentalRequests)
            .HasForeignKey(request => request.CarId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(request => request.UserId);
        builder.HasIndex(request => request.CarId);
        builder.HasIndex(request => new { request.CarId, request.StartDate, request.EndDate });
    }
}
