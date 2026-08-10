namespace VehicleWeatherService.Options;

public sealed class WeatherOptions
{
    public int FlightTimeoutSeconds { get; set; } = 3;
    public int CacheLifetimeMinutes { get; set; } = 30;
}