namespace VehicleWeatherService.Models;

public sealed class WeatherRecord
{
    public int Id { get; set; }

    public string RawJson { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}