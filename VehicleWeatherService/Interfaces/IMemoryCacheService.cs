using VehicleWeatherService.Models;

namespace VehicleWeatherService.Interfaces;

public interface IMemoryCacheService
{
    WeatherCacheEntry? FindNearby(
        double latitude,
        double longitude,
        double radiusMeters);

    void Set(WeatherCacheEntry weather);

}