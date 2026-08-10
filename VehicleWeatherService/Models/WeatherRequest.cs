namespace VehicleWeatherService.Models;

public sealed record WeatherRequest(
    double Latitude,
    double Longitude,
    Task<string?> Task);

