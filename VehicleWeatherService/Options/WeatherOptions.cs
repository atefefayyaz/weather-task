namespace VehicleWeatherService.Options;

public sealed class WeatherOptions
{
    public int RequestTimeoutSeconds { get; set; } = 3;
    public int LocationToleranceMeters { get; set; } = 100;
    public int MaxCachedLocations { get; set; } = 1000;
}