using Microsoft.Extensions.Caching.Memory;
using VehicleWeatherService.Interfaces;

namespace VehicleWeatherService.Services;

public sealed class MemoryCacheService : IMemoryCacheService
{
    private const string CacheKey = "weather_current";

    private readonly IMemoryCache _cache;


    public MemoryCacheService(
        IMemoryCache cache)
    {
        _cache = cache;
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
                        TimeSpan.FromMinutes(5)
                });
        }
        catch
        {
        }
    }
}