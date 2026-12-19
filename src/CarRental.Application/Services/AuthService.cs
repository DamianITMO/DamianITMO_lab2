using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.Abstractions.Services;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.DTOs;
using CarRental.Application.Mappings;
using CarRental.Domain.Entities;
using CarRental.Domain.Enums;
using CarRental.Domain.Exceptions;

namespace CarRental.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;

    private readonly IRoleRepository _roleRepo;

    private readonly IPasswordHasher _passwordHasher;

    private readonly IJwtTokenGenerator _jwtGenerator;

    private readonly IUnitOfWork _uow;

    public AuthService(
        IUserRepository userRepo,
        IRoleRepository roleRepo,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtGenerator,
        IUnitOfWork uow)
    {
        _userRepo = userRepo;
        _roleRepo = roleRepo;
        _passwordHasher = passwordHasher;
        _jwtGenerator = jwtGenerator;
        _uow = uow;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default)
    {
        User user = await _userRepo.GetByUsernameWithRolesAsync(dto.Username, cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid username or password.");

        if (!_passwordHasher.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid username or password.");

        return CreateResponse(user);
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.Password.Length < 6)
            throw new ArgumentException("Password must contain at least 6 characters.", nameof(dto));

        if (await _userRepo.ExistsByUsernameAsync(dto.Username, cancellationToken))
            throw new DuplicateUsernameException(dto.Username);

        if (await _userRepo.ExistsByEmailAsync(dto.Email, cancellationToken))
            throw new DuplicateEmailException(dto.Email);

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

        return CreateResponse(user);
    }

    private AuthResponseDto CreateResponse(User user) =>
        new(_jwtGenerator.GenerateToken(user), "Bearer", 3600, user.ToDto());
}
