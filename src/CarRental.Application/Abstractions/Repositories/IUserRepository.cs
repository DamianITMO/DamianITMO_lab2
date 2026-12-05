using CarRental.Domain.Entities;

namespace CarRental.Application.Abstractions.Repositories;

public interface IUserRepository
{
    /// <summary>
    /// Returns a non-deleted user by id (with roles), or null if not found / deleted.
    /// </summary>
    Task<User?> GetByIdWithRolesAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a user by id including soft-deleted ones (with roles).
    /// </summary>
    Task<User?> GetByIdWithRolesIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a non-deleted user by username (with roles).
    /// </summary>
    Task<User?> GetByUsernameWithRolesAsync(string username, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken = default);

    void Add(User user);

    void Update(User user);
}
