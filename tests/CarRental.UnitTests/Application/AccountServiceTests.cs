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

public class AccountServiceTests
{
    [Fact]
    public async Task ChangePasswordAsync_ShouldUpdatePasswordAndReturnNewToken_WhenCurrentPasswordIsValid()
    {
        var userId = Guid.NewGuid();
        User user = CreateUser(userId, passwordHash: "hashed-old");
        string oldStamp = user.SecurityStamp;

        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var hasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var jwt = new Mock<IJwtTokenGenerator>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);

        userRepo.Setup(r => r.GetByIdWithRolesAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        hasher.Setup(h => h.Verify("old-pass", "hashed-old")).Returns(true);
        hasher.Setup(h => h.Verify("new-pass", "hashed-old")).Returns(false);
        hasher.Setup(h => h.Hash("new-pass")).Returns("hashed-new");
        userRepo.Setup(r => r.Update(user));
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        jwt.Setup(j => j.GenerateToken(user)).Returns("new-token");

        AccountService service = CreateService(userRepo, hasher, jwt, uow);
        ChangePasswordDto dto = new("old-pass", "new-pass");

        AuthResponseDto response = await service.ChangePasswordAsync(userId, dto);

        response.AccessToken.Should().Be("new-token");
        user.PasswordHash.Should().Be("hashed-new");
        user.SecurityStamp.Should().NotBe(oldStamp);
        userRepo.Verify(r => r.Update(user), Times.Once);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChangePasswordAsync_ShouldThrowUnauthorized_WhenCurrentPasswordIsWrong()
    {
        var userId = Guid.NewGuid();
        User user = CreateUser(userId, passwordHash: "hashed-old");

        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var hasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var jwt = new Mock<IJwtTokenGenerator>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);

        userRepo.Setup(r => r.GetByIdWithRolesAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        hasher.Setup(h => h.Verify("wrong", "hashed-old")).Returns(false);

        AccountService service = CreateService(userRepo, hasher, jwt, uow);
        ChangePasswordDto dto = new("wrong", "new-pass");

        Func<Task> act = () => service.ChangePasswordAsync(userId, dto);
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task ChangeEmailAsync_ShouldUpdateEmailAndReturnNewToken_WhenValid()
    {
        var userId = Guid.NewGuid();
        User user = CreateUser(userId, email: "old@example.com", passwordHash: "hashed");
        string oldStamp = user.SecurityStamp;

        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var hasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var jwt = new Mock<IJwtTokenGenerator>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);

        userRepo.Setup(r => r.GetByIdWithRolesAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        hasher.Setup(h => h.Verify("pass", "hashed")).Returns(true);
        userRepo.Setup(r => r.ExistsByEmailAsync("new@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        userRepo.Setup(r => r.Update(user));
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        jwt.Setup(j => j.GenerateToken(user)).Returns("new-token");

        AccountService service = CreateService(userRepo, hasher, jwt, uow);
        ChangeEmailDto dto = new("pass", "new@example.com");

        AuthResponseDto response = await service.ChangeEmailAsync(userId, dto);

        response.AccessToken.Should().Be("new-token");
        user.Email.Should().Be("new@example.com");
        user.SecurityStamp.Should().NotBe(oldStamp);
    }

    [Fact]
    public async Task ChangeEmailAsync_ShouldThrowDuplicateEmail_WhenEmailTaken()
    {
        var userId = Guid.NewGuid();
        User user = CreateUser(userId, email: "old@example.com", passwordHash: "hashed");

        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var hasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var jwt = new Mock<IJwtTokenGenerator>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);

        userRepo.Setup(r => r.GetByIdWithRolesAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        hasher.Setup(h => h.Verify("pass", "hashed")).Returns(true);
        userRepo.Setup(r => r.ExistsByEmailAsync("taken@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        AccountService service = CreateService(userRepo, hasher, jwt, uow);
        ChangeEmailDto dto = new("pass", "taken@example.com");

        Func<Task> act = () => service.ChangeEmailAsync(userId, dto);
        await act.Should().ThrowAsync<DuplicateEmailException>();
    }

    [Fact]
    public async Task ChangeEmailAsync_ShouldThrowUnauthorized_WhenCurrentPasswordIsWrong()
    {
        var userId = Guid.NewGuid();
        User user = CreateUser(userId, passwordHash: "hashed");

        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var hasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var jwt = new Mock<IJwtTokenGenerator>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);

        userRepo.Setup(r => r.GetByIdWithRolesAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        hasher.Setup(h => h.Verify("wrong", "hashed")).Returns(false);

        AccountService service = CreateService(userRepo, hasher, jwt, uow);
        ChangeEmailDto dto = new("wrong", "new@example.com");

        Func<Task> act = () => service.ChangeEmailAsync(userId, dto);
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    private static User CreateUser(
        Guid? id = null,
        string email = "user@example.com",
        string passwordHash = "hashed-old")
    {
        User user = new(
            id ?? Guid.NewGuid(),
            "testuser",
            passwordHash,
            "John",
            "Doe",
            new DateOnly(1990, 1, 1),
            new DateOnly(2010, 1, 1),
            email);
        user.AddRole(new Role(Guid.NewGuid(), UserRole.Client));
        return user;
    }

    private static AccountService CreateService(
        Mock<IUserRepository> userRepo,
        Mock<IPasswordHasher> hasher,
        Mock<IJwtTokenGenerator> jwt,
        Mock<IUnitOfWork> uow)
    {
        return new AccountService(userRepo.Object, hasher.Object, jwt.Object, uow.Object);
    }
}
