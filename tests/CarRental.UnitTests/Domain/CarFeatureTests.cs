using CarRental.Domain.Entities;
using FluentAssertions;
using Xunit;

namespace CarRental.UnitTests.Domain;

public class CarFeatureTests
{
    private static CarFeature CreateFeature(
        Guid? id = null,
        Guid? carId = null,
        string name = "Climate control",
        string? description = "Dual-zone")
    {
        return new CarFeature(
            id ?? Guid.NewGuid(),
            carId ?? Guid.NewGuid(),
            name,
            description);
    }

    [Fact]
    public void Constructor_ShouldInitialize_AsNotDeleted()
    {
        CarFeature feature = CreateFeature();

        feature.IsDeleted.Should().BeFalse();
        feature.DeletedAt.Should().BeNull();
        feature.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void SoftDelete_ShouldMarkAsDeleted()
    {
        CarFeature feature = CreateFeature();

        feature.SoftDelete();

        feature.IsDeleted.Should().BeTrue();
        feature.DeletedAt.Should().NotBeNull();
        feature.DeletedAt!.Value.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void SoftDelete_ShouldThrow_WhenAlreadyDeleted()
    {
        CarFeature feature = CreateFeature();
        feature.SoftDelete();

        Action act = () => feature.SoftDelete();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*already deleted*");
    }

    [Fact]
    public void Restore_ShouldClearDeletedFlags()
    {
        CarFeature feature = CreateFeature();
        feature.SoftDelete();

        feature.Restore();

        feature.IsDeleted.Should().BeFalse();
        feature.DeletedAt.Should().BeNull();
    }

    [Fact]
    public void Restore_ShouldThrow_WhenNotDeleted()
    {
        CarFeature feature = CreateFeature();

        Action act = () => feature.Restore();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*not deleted*");
    }

    [Fact]
    public void Update_ShouldChangeNameAndDescription()
    {
        CarFeature feature = CreateFeature();

        feature.Update("Heated seats", "Front and rear");

        feature.Name.Should().Be("Heated seats");
        feature.Description.Should().Be("Front and rear");
    }

    [Fact]
    public void Update_ShouldThrow_WhenDeleted()
    {
        CarFeature feature = CreateFeature();
        feature.SoftDelete();

        Action act = () => feature.Update("New name");

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*deleted*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrow_WhenNameIsEmpty(string invalidName)
    {
        Action act = () => CreateFeature(name: invalidName);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenIdIsEmpty()
    {
        Action act = () => new CarFeature(Guid.Empty, Guid.NewGuid(), "Name");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenCarIdIsEmpty()
    {
        Action act = () => new CarFeature(Guid.NewGuid(), Guid.Empty, "Name");

        act.Should().Throw<ArgumentException>();
    }
}
