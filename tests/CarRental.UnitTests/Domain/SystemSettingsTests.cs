using CarRental.Domain.Entities;
using FluentAssertions;
using Xunit;

namespace CarRental.UnitTests.Domain;

public class SystemSettingsTests
{
    [Fact]
    public void CreateDefault_ShouldHaveMultiplier15()
    {
        var settings = SystemSettings.CreateDefault();

        settings.FineMultiplier.Should().Be(1.5m);
        settings.Id.Should().Be(SystemSettings.DefaultId);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void SetFineMultiplier_ShouldAcceptValidValues(decimal value)
    {
        var settings = SystemSettings.CreateDefault();

        settings.SetFineMultiplier(value);

        settings.FineMultiplier.Should().Be(value);
    }

    [Theory]
    [InlineData(0.9)]
    [InlineData(2.1)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(3)]
    public void SetFineMultiplier_ShouldRejectInvalidValues(decimal value)
    {
        var settings = SystemSettings.CreateDefault();

        Action act = () => settings.SetFineMultiplier(value);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Constructor_ShouldRejectInvalidMultiplier()
    {
        Action act = () => new SystemSettings(Guid.NewGuid(), 0.5m);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
