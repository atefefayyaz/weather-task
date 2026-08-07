using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Models;

namespace VehicleWeatherService.Services;

public sealed class WeatherService : IWeatherService
{
    private readonly IWeatherRepository _repository;
    private readonly IWeatherApiClient _apiClient;
    private readonly IMemoryCacheService _cache;

    private readonly SemaphoreSlim _weatherLock = new(1, 1);


    public WeatherService(
        IWeatherRepository repository,
        IWeatherApiClient apiClient,
        IMemoryCacheService cache)
    {
        _repository = repository;
        _apiClient = apiClient;
        _cache = cache;
    }
    public async Task<string?> GetCurrentWeatherAsync(
      double latitude,
      double longitude)
    {
        // 1- Check memory cache

        var json = _cache.Get();

        if (json != null)
        {
            return json;
        }

        // جلوگیری از اجرای همزمان دریافت از API
        // و ذخیره در دیتابیس

        await _weatherLock.WaitAsync();

        try
        {
            // دوباره Cache را چک می‌کنیم
            // شاید درخواست دیگری داده را گرفته باشد

            json = _cache.Get();

            if (json != null)
            {
                return json;
            }


            // 2- Get fresh data from API

            json = await _apiClient.GetWeatherAsync(
                latitude,
                longitude);


            if (json != null)
            {
                // Save last successful data

                await SaveWeatherAsync(json);


                // Update cache

                _cache.Set(json);


                return json;
            }


            // 3- API failed => get last successful data from database

            json = await _repository.GetCurrentAsync();


            if (json != null)
            {
                _cache.Set(json);

                return json;
            }


            // 4- No data exists

            return null;
        }
        finally
        {
            _weatherLock.Release();
        }
    }



    private async Task SaveWeatherAsync(string json)
    {
        try
        {
            var weather = new WeatherRecord
            {
                Id = 1,
                RawJson = json,
              //  UpdatedAt = DateTime.UtcNow
            };


            await _repository.SaveCurrentAsync(weather);
        }
        catch
        {
        }
    }
}