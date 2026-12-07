using Entities;
using Xunit;

namespace Services.Tests;

// The "on the map" rule: a country is shown only when it has mesh or devices.
public class CountryDeploymentTests
{
    private static CountryDeployment Country(decimal kilometers, int devices) => new()
    {
        CountryCode = "DK",
        Name = new LocalizedText("Denmark", "Dinamarca", "Danemark"),
        KilometersOfMesh = kilometers,
        NumberOfDevices = devices,
        Info = new LocalizedText("", "", "")
    };

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(0.01, 0, true)]
    [InlineData(0, 1, true)]
    [InlineData(12.5, 3, true)]
    public void Is_on_the_map_only_with_kilometers_or_devices(double kilometers, int devices, bool expected)
    {
        Assert.Equal(expected, Country((decimal)kilometers, devices).IsOnMap);
    }
}