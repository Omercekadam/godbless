using System.Globalization;
using Godbless.Core.Bridge;
using Godbless.Core.Weather;

namespace Godbless.Tests.Weather;

public class WeatherPageTests
{
    [Fact]
    public void Url_uses_dots_and_signs_in_turkish_culture()
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        try
        {
            Assert.Equal("https://www.meteoblue.com/tr/hava/hafta/40.155N26.414E?day=3", WeatherPage.Url(40.15531, 26.41416, 3));
            Assert.Equal("https://www.meteoblue.com/tr/hava/hafta/-33.868N151.207E?day=6", WeatherPage.Url(-33.86785, 151.20732, 6));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData(40.1, 26.4, 1, true)]
    [InlineData(-90, 180, 14, true)]
    [InlineData(40.1, 26.4, 0, false)]
    [InlineData(40.1, 26.4, 15, false)]
    [InlineData(90.1, 0, 1, false)]
    [InlineData(0, -180.1, 1, false)]
    [InlineData(double.NaN, 0, 1, false)]
    [InlineData(0, double.PositiveInfinity, 1, false)]
    public void Command_accepts_only_real_places_and_days(double lat, double lon, int day, bool ok) =>
        Assert.Equal(ok, new WeatherOpenDayCommand(lat, lon, day).IsValid());
}
