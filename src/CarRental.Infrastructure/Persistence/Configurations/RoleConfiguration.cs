using CarRental.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Infrastructure.Persistence.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");

        builder.HasKey(role => role.Id);

        builder.Property(role => role.Id).ValueGeneratedNever();

        builder.Property(role => role.Name)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(role => role.Name).IsUnique();

        builder.HasMany(role => role.Users)
            .WithMany(user => user.Roles)
            .UsingEntity<Dictionary<string, object>>(
                "user_roles",
                right => right.HasOne<User>().WithMany().HasForeignKey("user_id"),
                left => left.HasOne<Role>().WithMany().HasForeignKey("role_id"),
                join =>
                {
                    join.HasKey("role_id", "user_id");
                    join.ToTable("user_roles");
                });

        builder.Navigation(role => role.Users)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
