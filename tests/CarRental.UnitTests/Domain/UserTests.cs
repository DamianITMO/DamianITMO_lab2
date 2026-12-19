using CarRental.Domain.Entities;
using FluentAssertions;
using Xunit;

namespace CarRental.UnitTests.Domain;

public class UserTests
{
    [Fact]
    public void SoftDelete_ShouldMarkUserAsDeleted()
    {
        User user = CreateUser("soft_delete_user");

        user.SoftDelete();

        user.IsDeleted.Should().BeTrue();
        user.DeletedAt.Should().NotBeNull();
        user.DeletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void SoftDelete_ShouldThrow_WhenAlreadyDeleted()
    {
        User user = CreateUser("already_deleted");
        user.SoftDelete();

        Action act = () => user.SoftDelete();

        act.Should().ThrowExactly<InvalidOperationException>()
            .WithMessage("*already deleted*");
    }

    [Fact]
    public void Restore_ShouldClearDeletedFlags()
    {
        User user = CreateUser("restore_user");
        user.SoftDelete();

        user.Restore();

        user.IsDeleted.Should().BeFalse();
        user.DeletedAt.Should().BeNull();
    }

    [Fact]
    public void Restore_ShouldThrow_WhenNotDeleted()
    {
        User user = CreateUser("not_deleted");

        Action act = () => user.Restore();

        act.Should().ThrowExactly<InvalidOperationException>()
            .WithMessage("*not deleted*");
    }

    [Fact]
    public void AddRole_ShouldThrow_WhenUserIsDeleted()
    {
        User user = CreateUser("deleted_for_role");
        user.SoftDelete();
        Role role = new(Guid.NewGuid(), Domain.Enums.UserRole.Manager);

        Action act = () => user.AddRole(role);

        act.Should().ThrowExactly<InvalidOperationException>()
            .WithMessage("*deleted user*");
    }

    private static User CreateUser(string username)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        return new User(
            Guid.NewGuid(),
            username,
            "hash",
            "Test",
            "User",
            today.AddYears(-25),
            today.AddYears(-5),
            $"{username}@example.com");
    }
}
