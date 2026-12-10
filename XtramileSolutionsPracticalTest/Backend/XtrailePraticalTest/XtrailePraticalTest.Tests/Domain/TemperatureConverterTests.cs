using XtrailePraticalTest.Domain.Services;

namespace XtrailePraticalTest.Tests.Domain;

public sealed class TemperatureConverterTests {

    [Theory]
    [InlineData(32, 0)]
    [InlineData(212, 100)]
    [InlineData(-40, -40)]
    [InlineData(0, -17.78)]
    public void FahrenheitToCelsius_ReturnsExpectedValue(double fahrenheit, double expectedCelsius) {
        var celsius = TemperatureConverter.FahrenheitToCelsius(fahrenheit);

        Assert.Equal(expectedCelsius, celsius, 2);
    }
}
