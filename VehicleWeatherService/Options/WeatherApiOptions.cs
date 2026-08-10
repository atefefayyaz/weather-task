namespace VehicleWeatherService.Options;

public sealed class WeatherApiOptions
{
    public string BaseUrl { get; set; } = "";
    public int ApiTimeoutMilliseconds { get; set; } = 2500;

}