using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Options;

namespace VehicleWeatherService.Services;

public sealed class MemoryCacheService : IMemoryCacheService
{
    private const string CacheKey = "weather_current";

    private readonly IMemoryCache _cache;
    private readonly WeatherOptions _options;

    public MemoryCacheService(
        IMemoryCache cache,
        IOptions<WeatherOptions> options)
    {
        _cache = cache;
        _options = options.Value;
    }

    public string? Get()
    {
        try
        {
            return _cache.Get<string>(CacheKey);
        }
        catch
        {
            return null;
        }
    }

    public void Set(string json)
    {
        try
        {
            _cache.Set(
                CacheKey,
                json,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow =
                        TimeSpan.FromMinutes(
                            _options.CacheLifetimeMinutes)
                });
        }
        catch
        {
            // Cache failure نباید باعث fail شدن Weather Request شود.
        }
    }
}