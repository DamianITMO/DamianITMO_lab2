using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.Abstractions.Services;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.DTOs;
using CarRental.Application.Mappings;
using CarRental.Domain.Entities;
using CarRental.Domain.Exceptions;

namespace CarRental.Application.Services;

public class AccountService : IAccountService
{
    private readonly IUserRepository _userRepo;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtGenerator;
    private readonly IUnitOfWork _uow;

    public AccountService(
        IUserRepository userRepo,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtGenerator,
        IUnitOfWork uow)
    {
        _userRepo = userRepo;
        _passwordHasher = passwordHasher;
        _jwtGenerator = jwtGenerator;
        _uow = uow;
    }

    public async Task<AuthResponseDto> ChangePasswordAsync(
        Guid userId,
        ChangePasswordDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto.NewPassword.Length < 6)
            throw new ArgumentException("Password must contain at least 6 characters.", nameof(dto));

        User user = await _userRepo.GetByIdWithRolesAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException($"User '{userId}' was not found.");

        if (!_passwordHasher.Verify(dto.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedAccessException("Current password is incorrect.");

        if (_passwordHasher.Verify(dto.NewPassword, user.PasswordHash))
            throw new ArgumentException("New password must be different from the current password.", nameof(dto));

        user.ChangePassword(_passwordHasher.Hash(dto.NewPassword));
        _userRepo.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        return CreateResponse(user);
    }

    public async Task<AuthResponseDto> ChangeEmailAsync(
        Guid userId,
        ChangeEmailDto dto,
        CancellationToken cancellationToken = default)
    {
        User user = await _userRepo.GetByIdWithRolesAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException($"User '{userId}' was not found.");

        if (!_passwordHasher.Verify(dto.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedAccessException("Current password is incorrect.");

        string newEmail = dto.NewEmail.Trim();

        if (string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("New email must be different from the current email.", nameof(dto));

        if (await _userRepo.ExistsByEmailAsync(newEmail, cancellationToken))
            throw new DuplicateEmailException(newEmail);

        user.ChangeEmail(newEmail);
        user.RegenerateSecurityStamp();
        _userRepo.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        return CreateResponse(user);
    }

    private AuthResponseDto CreateResponse(User user) =>
        new(_jwtGenerator.GenerateToken(user), "Bearer", 3600, user.ToDto());
}
