using System.Globalization;

namespace Godbless.Core.Weather;

// Tiklanan gunun ayrintili hava sayfasi (meteoblue). Adres sabittir; arayuzden yalnizca koordinat ve gun sirasi gelir.
public static class WeatherPage
{
    public const int MaxDay = 14;

    public static bool IsValid(double lat, double lon, int day) =>
        double.IsFinite(lat) && double.IsFinite(lon) && Math.Abs(lat) <= 90 && Math.Abs(lon) <= 180 && day is >= 1 and <= MaxDay;

    // Guney ve bati eksi sayiyla yazilir: "33.868S" bicimini site tanimayip son bakilan sehre donuyor. day: 1 = bugun.
    public static string Url(double lat, double lon, int day) =>
        string.Create(CultureInfo.InvariantCulture, $"https://www.meteoblue.com/tr/hava/hafta/{lat:0.000}N{lon:0.000}E?day={day}");
}
