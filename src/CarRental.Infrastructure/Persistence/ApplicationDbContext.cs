using CarRental.Domain.Entities;
using CarRental.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    public DbSet<Car> Cars => Set<Car>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<RentalRequest> RentalRequests => Set<RentalRequest>();

    public DbSet<RentalContract> RentalContracts => Set<RentalContract>();

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new CarConfiguration());
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new RoleConfiguration());
        modelBuilder.ApplyConfiguration(new RentalRequestConfiguration());
        modelBuilder.ApplyConfiguration(new RentalContractConfiguration());

        // Soft-delete filter: exclude deleted users from all queries by default.
        modelBuilder.Entity<User>().HasQueryFilter(user => !user.IsDeleted);
    }
}
