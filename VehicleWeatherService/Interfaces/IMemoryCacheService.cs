using VehicleWeatherService.Models;

namespace VehicleWeatherService.Interfaces;

public interface IMemoryCacheService
{
    string? Get();

    void Set(string weather);

}