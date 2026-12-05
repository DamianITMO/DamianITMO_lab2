using CarRental.Application.Abstractions.Repositories;
using CarRental.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<User?> GetByIdWithRolesAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Users
            .Include(user => user.Roles)
            .FirstOrDefaultAsync(user => user.Id == id && !user.IsDeleted, cancellationToken);

    public Task<User?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Users
            .Include(user => user.Roles)
            .FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<User?> GetByUsernameWithRolesAsync(string username, CancellationToken cancellationToken = default) =>
        _context.Users
            .Include(user => user.Roles)
            .FirstOrDefaultAsync(user => user.Username == username && !user.IsDeleted, cancellationToken);

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<User> query = _context.Users
            .AsNoTracking()
            .Include(user => user.Roles)
            .Where(user => !user.IsDeleted);

        int totalCount = await query.CountAsync(cancellationToken);
        List<User> items = await query
            .OrderBy(user => user.Username)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
        // Username must remain unique even among soft-deleted users
        _context.Users.AnyAsync(user => user.Username == username, cancellationToken);

    public void Add(User user)
    {
        _context.Users.Add(user);
    }

    public void Update(User user)
    {
        _context.Users.Update(user);
    }
}
