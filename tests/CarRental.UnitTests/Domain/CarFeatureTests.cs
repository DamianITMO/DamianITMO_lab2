using CarRental.Domain.Entities;
using FluentAssertions;
using Xunit;

namespace CarRental.UnitTests.Domain;

public class CarFeatureTests
{
    private static CarFeature CreateFeature() =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Climate control", "Dual-zone A/C");

    [Fact]
    public void Constructor_SetsDefaults_NotDeleted()
    {
        CarFeature feature = CreateFeature();

        feature.IsDeleted.Should().BeFalse();
        feature.DeletedAt.Should().BeNull();
        feature.Name.Should().Be("Climate control");
        feature.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void SoftDelete_MarksAsDeleted()
    {
        CarFeature feature = CreateFeature();

        feature.SoftDelete();

        feature.IsDeleted.Should().BeTrue();
        feature.DeletedAt.Should().NotBeNull();
        feature.DeletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void SoftDelete_WhenAlreadyDeleted_Throws()
    {
        CarFeature feature = CreateFeature();
        feature.SoftDelete();

        Action act = () => feature.SoftDelete();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*already deleted*");
    }

    [Fact]
    public void Restore_ClearsSoftDeleteFlags()
    {
        CarFeature feature = CreateFeature();
        feature.SoftDelete();

        feature.Restore();

        feature.IsDeleted.Should().BeFalse();
        feature.DeletedAt.Should().BeNull();
    }

    [Fact]
    public void Restore_WhenNotDeleted_Throws()
    {
        CarFeature feature = CreateFeature();

        Action act = () => feature.Restore();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*not deleted*");
    }

    [Fact]
    public void Update_WhenDeleted_Throws()
    {
        CarFeature feature = CreateFeature();
        feature.SoftDelete();

        Action act = () => feature.Update("New name");

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*deleted*");
    }

    [Fact]
    public void Update_WhenActive_ChangesNameAndDescription()
    {
        CarFeature feature = CreateFeature();

        feature.Update("Heated seats", "Front seats");

        feature.Name.Should().Be("Heated seats");
        feature.Description.Should().Be("Front seats");
    }
}
