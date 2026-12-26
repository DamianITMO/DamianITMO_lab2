using CarRental.Domain.Entities;
using FluentAssertions;
using Xunit;

namespace CarRental.UnitTests.Domain;

public class UserTests
{
    [Fact]
    public void Constructor_ShouldGenerateSecurityStamp()
    {
        User user = CreateUser();
        user.SecurityStamp.Should().NotBeNullOrWhiteSpace();
        user.SecurityStamp.Length.Should().Be(32);
    }

    [Fact]
    public void ChangePassword_ShouldUpdateHashAndRegenerateStamp()
    {
        User user = CreateUser(passwordHash: "old-hash");
        string oldStamp = user.SecurityStamp;

        user.ChangePassword("new-hash");

        user.PasswordHash.Should().Be("new-hash");
        user.SecurityStamp.Should().NotBe(oldStamp);
        user.SecurityStamp.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void ChangePassword_ShouldThrow_WhenHashIsEmpty()
    {
        User user = CreateUser();
        Action act = () => user.ChangePassword(" ");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ChangeEmail_ShouldUpdateEmail()
    {
        User user = CreateUser(email: "old@example.com");
        user.ChangeEmail("new@example.com");
        user.Email.Should().Be("new@example.com");
    }

    [Fact]
    public void ChangeEmail_ShouldThrow_WhenEmpty()
    {
        User user = CreateUser();
        Action act = () => user.ChangeEmail("  ");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void RegenerateSecurityStamp_ShouldChangeStamp()
    {
        User user = CreateUser();
        string old = user.SecurityStamp;
        user.RegenerateSecurityStamp();
        user.SecurityStamp.Should().NotBe(old);
    }

    private static User CreateUser(string email = "user@example.com", string passwordHash = "hash")
    {
        return new User(
            Guid.NewGuid(),
            "testuser",
            passwordHash,
            "John",
            "Doe",
            new DateOnly(1990, 1, 1),
            new DateOnly(2010, 1, 1),
            email);
    }
}
