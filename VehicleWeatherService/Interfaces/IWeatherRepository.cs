using VehicleWeatherService.Models;

namespace VehicleWeatherService.Interfaces;

public interface IWeatherRepository
{
    Task<string?> GetCurrentAsync();

    Task SaveCurrentAsync(WeatherRecord weather);
}