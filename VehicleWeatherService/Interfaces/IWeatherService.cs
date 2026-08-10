using VehicleWeatherService.Models;

namespace VehicleWeatherService.Interfaces;

public interface IWeatherService
{
    Task<string?> GetCurrentWeatherAsync(double latitude, double longitude, CancellationToken cancellationToken);
}