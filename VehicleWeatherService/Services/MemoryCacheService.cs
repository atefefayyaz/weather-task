using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Ngb.Geographic;
using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Models;
using VehicleWeatherService.Options;

namespace VehicleWeatherService.Services;

public sealed class MemoryCacheService : IMemoryCacheService
{
    private const string LocationKeys = "weather:locations";

    private readonly IMemoryCache _cache;
    private readonly IOptions<WeatherOptions> options;

    private readonly object _lock = new();

    public MemoryCacheService(IMemoryCache cache, IOptions<WeatherOptions> options)
    {
        _cache = cache;
        this.options = options;
    }

    public WeatherCacheEntry? FindNearby(
        double latitude,
        double longitude,
        double radiusMeters)
    {
        lock (_lock)
        {
            var keys =
                _cache.Get<List<string>>(LocationKeys);

            if (keys is null)
            {
                return null;
            }

            var requestedLocation =
                new GeoCoordinate(
                    longitude,
                    latitude);

            foreach (var key in keys)
            {
                var entry =
                    _cache.Get<WeatherCacheEntry>(key);

                if (entry is null)
                {
                    continue;
                }

                var cachedLocation =
                    new GeoCoordinate(
                        entry.Longitude,
                        entry.Latitude);

                var distance =
                    requestedLocation.DistanceTo(
                        cachedLocation);

                if (distance <= radiusMeters)
                {
                    return entry;
                }
            }

            return null;
        }
    }

    public void Set(WeatherCacheEntry entry)
    {
        lock (_lock)
        {
            var key =
                CreateKey(
                    entry.Latitude,
                    entry.Longitude);

            var keys =
                _cache.Get<List<string>>(
                    LocationKeys)
                ?? new List<string>();

            // اگر همین مختصات قبلاً وجود دارد،
            // فقط مقدار آن را به‌روز کن.
            if (keys.Contains(key))
            {
                _cache.Set(key, entry);
                return;
            }

            // جلوگیری از رشد بی‌نهایت Cache
            if (keys.Count >= options.Value.MaxCachedLocations)
            {
                var oldestKey = keys[0];

                keys.RemoveAt(0);

                _cache.Remove(oldestKey);
            }

            keys.Add(key);

            _cache.Set(key, entry);

            _cache.Set(LocationKeys, keys);
        }
    }

    private static string CreateKey(
        double latitude,
        double longitude)
    {
        return $"weather:{latitude}:{longitude}";
    }
}