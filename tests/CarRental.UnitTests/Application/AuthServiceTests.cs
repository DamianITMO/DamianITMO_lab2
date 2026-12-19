using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.Abstractions.Services;
using CarRental.Application.DTOs;
using CarRental.Application.Services;
using CarRental.Domain.Entities;
using CarRental.Domain.Enums;
using CarRental.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace CarRental.UnitTests.Application;

public class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_ShouldCreateClientAndReturnToken_WhenUsernameIsUnique()
    {
        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var roleRepo = new Mock<IRoleRepository>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var tokenGenerator = new Mock<IJwtTokenGenerator>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        User? savedUser = null;
        Role clientRole = new(Guid.NewGuid(), UserRole.Client);
        RegisterDto dto = CreateRegisterDto("new_client");

        userRepo
            .Setup(repo => repo.ExistsByUsernameAsync(dto.Username, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        userRepo
            .Setup(repo => repo.ExistsByEmailAsync(dto.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        roleRepo
            .Setup(repo => repo.GetByRoleTypeAsync(UserRole.Client, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clientRole);
        passwordHasher
            .Setup(hasher => hasher.Hash(dto.Password))
            .Returns("hashed-password");
        userRepo
            .Setup(repo => repo.Add(It.IsAny<User>()))
            .Callback<User>(user => savedUser = user);
        unitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        tokenGenerator
            .Setup(generator => generator.GenerateToken(It.IsAny<User>()))
            .Returns("access-token");

        var service = new AuthService(
            userRepo.Object,
            roleRepo.Object,
            passwordHasher.Object,
            tokenGenerator.Object,
            unitOfWork.Object);

        AuthResponseDto response = await service.RegisterAsync(dto);

        response.AccessToken.Should().Be("access-token");
        response.TokenType.Should().Be("Bearer");
        response.User.Username.Should().Be(dto.Username);
        savedUser.Should().NotBeNull();
        User createdUser = savedUser ?? throw new InvalidOperationException("User was not saved.");
        createdUser.PasswordHash.Should().Be("hashed-password");
        createdUser.Roles.Should().ContainSingle(role => role.Name == UserRole.Client);
    }

    [Fact]
    public async Task RegisterAsync_ShouldThrowDuplicateUsername_WhenUsernameExists()
    {
        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var roleRepo = new Mock<IRoleRepository>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var tokenGenerator = new Mock<IJwtTokenGenerator>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        RegisterDto dto = CreateRegisterDto("taken_user");

        userRepo
            .Setup(repo => repo.ExistsByUsernameAsync(dto.Username, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new AuthService(
            userRepo.Object,
            roleRepo.Object,
            passwordHasher.Object,
            tokenGenerator.Object,
            unitOfWork.Object);

        Func<Task> act = () => service.RegisterAsync(dto);

        await act.Should().ThrowExactlyAsync<DuplicateUsernameException>();
        userRepo.Verify(repo => repo.Add(It.IsAny<User>()), Times.Never);
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowUnauthorized_WhenPasswordIsWrong()
    {
        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var roleRepo = new Mock<IRoleRepository>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var tokenGenerator = new Mock<IJwtTokenGenerator>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        User user = CreateUser("client");
        LoginDto dto = new("client", "bad-password");

        userRepo
            .Setup(repo => repo.GetByUsernameWithRolesAsync(dto.Username, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        passwordHasher
            .Setup(hasher => hasher.Verify(dto.Password, user.PasswordHash))
            .Returns(false);

        var service = new AuthService(
            userRepo.Object,
            roleRepo.Object,
            passwordHasher.Object,
            tokenGenerator.Object,
            unitOfWork.Object);

        Func<Task> act = () => service.LoginAsync(dto);

        await act.Should().ThrowExactlyAsync<UnauthorizedAccessException>();
        tokenGenerator.Verify(generator => generator.GenerateToken(It.IsAny<User>()), Times.Never);
    }

    private static RegisterDto CreateRegisterDto(string username)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        return new RegisterDto(
            username,
            "Password123!",
            "Test",
            "User",
            $"{username}@example.com",
            today.AddYears(-25),
            today.AddYears(-5));
    }

    private static User CreateUser(string username)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var user = new User(
            Guid.NewGuid(),
            username,
            "hash",
            "Test",
            "User",
            today.AddYears(-25),
            today.AddYears(-5),
            $"{username}@example.com");

        user.AddRole(new Role(Guid.NewGuid(), UserRole.Client));

        return user;
    }
}
