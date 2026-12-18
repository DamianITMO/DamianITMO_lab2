using CarRental.Domain.Entities;
using FluentAssertions;
using Xunit;

namespace CarRental.UnitTests.Domain;

public class UserTests
{
    [Fact]
    public void SoftDelete_ShouldMarkUserAsDeleted()
    {
        User user = CreateUser();

        user.SoftDelete();

        user.IsDeleted.Should().BeTrue();
        user.DeletedAt.Should().NotBeNull();
        user.DeletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void SoftDelete_ShouldThrow_WhenAlreadyDeleted()
    {
        User user = CreateUser();
        user.SoftDelete();

        Action act = () => user.SoftDelete();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*already deleted*");
    }

    [Fact]
    public void Restore_ShouldClearDeletedFlags()
    {
        User user = CreateUser();
        user.SoftDelete();

        user.Restore();

        user.IsDeleted.Should().BeFalse();
        user.DeletedAt.Should().BeNull();
    }

    [Fact]
    public void Restore_ShouldThrow_WhenNotDeleted()
    {
        User user = CreateUser();

        Action act = () => user.Restore();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*not deleted*");
    }

    [Fact]
    public void User_ShouldNotBeDeleted_WhenCreated()
    {
        User user = CreateUser();

        user.IsDeleted.Should().BeFalse();
        user.DeletedAt.Should().BeNull();
    }

    private static User CreateUser()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        return new User(
            Guid.NewGuid(),
            "testuser",
            "hash",
            "Test",
            "User",
            today.AddYears(-30),
            today.AddYears(-10),
            "test@example.com");
    }
}
