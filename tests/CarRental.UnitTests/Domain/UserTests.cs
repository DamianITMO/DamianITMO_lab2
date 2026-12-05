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
    public void SoftDelete_ShouldThrow_WhenUserIsAlreadyDeleted()
    {
        User user = CreateUser();
        user.SoftDelete();

        Action act = () => user.SoftDelete();

        act.Should().Throw<InvalidOperationException>().WithMessage("*already deleted*");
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
    public void Restore_ShouldThrow_WhenUserIsNotDeleted()
    {
        User user = CreateUser();

        Action act = () => user.Restore();

        act.Should().Throw<InvalidOperationException>().WithMessage("*not deleted*");
    }

    private static User CreateUser()
    {
        return new User(
            Guid.NewGuid(),
            "testuser",
            "hashedpassword",
            "John",
            "Doe",
            new DateOnly(1990, 1, 1),
            new DateOnly(2010, 1, 1),
            "john.doe@example.com");
    }
}
