using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.Abstractions.Services;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.Common;
using CarRental.Application.DTOs;
using CarRental.Application.Mappings;
using CarRental.Domain.Entities;
using CarRental.Domain.Enums;
using CarRental.Domain.Exceptions;

namespace CarRental.Application.Services;

public class UserManagementService : IUserManagementService
{
    private readonly IUserRepository _userRepo;

    private readonly IRoleRepository _roleRepo;

    private readonly IPasswordHasher _passwordHasher;

    private readonly IUnitOfWork _uow;

    public UserManagementService(
        IUserRepository userRepo,
        IRoleRepository roleRepo,
        IPasswordHasher passwordHasher,
        IUnitOfWork uow)
    {
        _userRepo = userRepo;
        _roleRepo = roleRepo;
        _passwordHasher = passwordHasher;
        _uow = uow;
    }

    public async Task<PagedResult<UserDto>> GetUsersAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        int normalizedPage = Math.Max(1, page);
        int normalizedPageSize = Math.Clamp(pageSize, 1, 100);

        (IReadOnlyList<User> users, int totalCount) = await _userRepo.GetPagedAsync(
            normalizedPage,
            normalizedPageSize,
            cancellationToken);

        return new PagedResult<UserDto>(
            users.Select(user => user.ToDto()).ToList(),
            totalCount,
            normalizedPage,
            normalizedPageSize);
    }

    public async Task<UserDto> CreateUserAsync(CreateUserDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.Password.Length < 6)
            throw new ArgumentException("Password must contain at least 6 characters.", nameof(dto));

        if (await _userRepo.ExistsByUsernameAsync(dto.Username, cancellationToken))
            throw new DuplicateUsernameException(dto.Username);

        Role clientRole = await _roleRepo.GetByRoleTypeAsync(UserRole.Client, cancellationToken)
            ?? throw new InvalidOperationException("Client role was not found.");

        var user = new User(
            Guid.NewGuid(),
            dto.Username,
            _passwordHasher.Hash(dto.Password),
            dto.FirstName,
            dto.LastName,
            dto.DateOfBirth,
            dto.LicenseDate,
            dto.Email);

        user.AddRole(clientRole);
        _userRepo.Add(user);
        await _uow.SaveChangesAsync(cancellationToken);

        return user.ToDto();
    }

    public async Task AssignRoleAsync(
        Guid userId,
        AssignRoleDto dto,
        CancellationToken cancellationToken = default)
    {
        User user = await _userRepo.GetByIdWithRolesAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException($"User '{userId}' was not found.");

        Role role = await _roleRepo.GetByRoleTypeAsync(dto.Role, cancellationToken)
            ?? throw new KeyNotFoundException($"Role '{dto.Role}' was not found.");

        user.AddRole(role);
        _userRepo.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async Task SoftDeleteUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        User user = await _userRepo.GetByIdWithRolesIncludingDeletedAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException($"User '{userId}' was not found.");

        user.SoftDelete();
        _userRepo.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async Task RestoreUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        User user = await _userRepo.GetByIdWithRolesIncludingDeletedAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException($"User '{userId}' was not found.");

        user.Restore();
        _userRepo.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
