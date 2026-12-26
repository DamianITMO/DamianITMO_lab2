using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.Abstractions.Services;
using CarRental.Application.DTOs;
using CarRental.Application.Services;
using CarRental.Domain.Entities;
using CarRental.Domain.Enums;
using FluentAssertions;
using Moq;
using Xunit;

namespace CarRental.UnitTests.Application;

public class UserManagementServiceTests
{
    [Fact]
    public async Task CreateUserAsync_ShouldAssignClientRoleAndSave()
    {
        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var roleRepo = new Mock<IRoleRepository>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        User? savedUser = null;
        Role clientRole = new(Guid.NewGuid(), UserRole.Client);
        CreateUserDto dto = CreateUserDto("created_user");

        userRepo
            .Setup(repo => repo.ExistsByUsernameAsync(dto.Username, It.IsAny<CancellationToken>()))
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

        var service = new UserManagementService(userRepo.Object, roleRepo.Object, passwordHasher.Object, unitOfWork.Object);

        UserDto result = await service.CreateUserAsync(dto);

        result.Username.Should().Be(dto.Username);
        result.Roles.Should().Contain(nameof(UserRole.Client));
        savedUser.Should().NotBeNull();
        savedUser?.PasswordHash.Should().Be("hashed-password");
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AssignRoleAsync_ShouldThrow_WhenRoleAlreadyAssigned()
    {
        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var roleRepo = new Mock<IRoleRepository>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        Role clientRole = new(Guid.NewGuid(), UserRole.Client);
        User user = CreateUser("client", clientRole);

        userRepo
            .Setup(repo => repo.GetByIdWithRolesAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        roleRepo
            .Setup(repo => repo.GetByRoleTypeAsync(UserRole.Client, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clientRole);

        var service = new UserManagementService(userRepo.Object, roleRepo.Object, passwordHasher.Object, unitOfWork.Object);

        Func<Task> act = () => service.AssignRoleAsync(user.Id, new AssignRoleDto(UserRole.Client));

        await act.Should().ThrowExactlyAsync<InvalidOperationException>();
        userRepo.Verify(repo => repo.Update(It.IsAny<User>()), Times.Never);
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SoftDeleteUserAsync_ShouldMarkUserAsDeletedAndSave()
    {
        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var roleRepo = new Mock<IRoleRepository>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        Role clientRole = new(Guid.NewGuid(), UserRole.Client);
        User user = CreateUser("to_delete", clientRole);

        userRepo
            .Setup(repo => repo.GetByIdWithRolesAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        userRepo
            .Setup(repo => repo.Update(user));
        unitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var service = new UserManagementService(userRepo.Object, roleRepo.Object, passwordHasher.Object, unitOfWork.Object);

        await service.SoftDeleteUserAsync(user.Id);

        user.IsDeleted.Should().BeTrue();
        user.DeletedAt.Should().NotBeNull();
        userRepo.Verify(repo => repo.Update(user), Times.Once);
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SoftDeleteUserAsync_ShouldThrow_WhenUserNotFound()
    {
        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var roleRepo = new Mock<IRoleRepository>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        Guid missingId = Guid.NewGuid();

        userRepo
            .Setup(repo => repo.GetByIdWithRolesAsync(missingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var service = new UserManagementService(userRepo.Object, roleRepo.Object, passwordHasher.Object, unitOfWork.Object);

        Func<Task> act = () => service.SoftDeleteUserAsync(missingId);

        await act.Should().ThrowExactlyAsync<KeyNotFoundException>();
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RestoreUserAsync_ShouldRestoreDeletedUserAndSave()
    {
        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var roleRepo = new Mock<IRoleRepository>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        Role clientRole = new(Guid.NewGuid(), UserRole.Client);
        User user = CreateUser("to_restore", clientRole);
        user.SoftDelete();

        userRepo
            .Setup(repo => repo.GetByIdIncludingDeletedAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        userRepo
            .Setup(repo => repo.Update(user));
        unitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var service = new UserManagementService(userRepo.Object, roleRepo.Object, passwordHasher.Object, unitOfWork.Object);

        await service.RestoreUserAsync(user.Id);

        user.IsDeleted.Should().BeFalse();
        user.DeletedAt.Should().BeNull();
        userRepo.Verify(repo => repo.Update(user), Times.Once);
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RestoreUserAsync_ShouldThrow_WhenUserNotFound()
    {
        var userRepo = new Mock<IUserRepository>(MockBehavior.Strict);
        var roleRepo = new Mock<IRoleRepository>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        Guid missingId = Guid.NewGuid();

        userRepo
            .Setup(repo => repo.GetByIdIncludingDeletedAsync(missingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var service = new UserManagementService(userRepo.Object, roleRepo.Object, passwordHasher.Object, unitOfWork.Object);

        Func<Task> act = () => service.RestoreUserAsync(missingId);

        await act.Should().ThrowExactlyAsync<KeyNotFoundException>();
        unitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static CreateUserDto CreateUserDto(string username)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        return new CreateUserDto(
            username,
            "Password123!",
            "Test",
            "User",
            $"{username}@example.com",
            today.AddYears(-25),
            today.AddYears(-5));
    }

    private static User CreateUser(string username, Role role)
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

        user.AddRole(role);

        return user;
    }
}
