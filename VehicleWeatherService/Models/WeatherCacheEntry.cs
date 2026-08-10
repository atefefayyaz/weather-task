namespace VehicleWeatherService.Models;

public sealed record WeatherCacheEntry(
    double Latitude,
    double Longitude,
    string RawJson,
    DateTime CreatedAtUtc);