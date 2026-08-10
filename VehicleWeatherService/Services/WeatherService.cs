using Microsoft.Extensions.Options;
using Ngb.Geographic;
using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Models;
using VehicleWeatherService.Options;

namespace VehicleWeatherService.Services;

public sealed class WeatherService : IWeatherService
{
    private readonly IWeatherApiClient _apiClient;
    private readonly IMemoryCacheService _cache;
    private readonly WeatherOptions _options;
    private readonly WeatherApiOptions _apiOptions;

    private readonly object _requestLock = new();
    private readonly List<WeatherRequest> _inFlightRequests = new();

    public WeatherService(
        IWeatherApiClient apiClient,
        IMemoryCacheService cache,
        IOptions<WeatherOptions> options,
        IOptions<WeatherApiOptions> apiOptions)
    {
        _apiClient = apiClient;
        _cache = cache;
        _options = options.Value;
        _apiOptions = apiOptions.Value;
    }

    public async Task<string?> GetCurrentWeatherAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        // First, check the cache.
        var cached = _cache.FindNearby(
            latitude,
            longitude,
            _options.LocationToleranceMeters);

        if (cached is not null)
        {
            return cached.RawJson;
        }

        WeatherRequest? request;

        lock (_requestLock)
        {
            request = FindInFlightRequest(
                latitude,
                longitude);

            if (request is null)
            {
                request = CreateInFlightRequest(
                    latitude,
                    longitude);

                _inFlightRequests.Add(request);

                _ = RemoveWhenCompletedAsync(request);
            }
        }

        return await request.Task.WaitAsync(
            cancellationToken);
    }

    private WeatherRequest? FindInFlightRequest(
        double latitude,
        double longitude)
    {
        var requestedLocation =
            new GeoCoordinate(
                longitude,
                latitude);

        foreach (var request in _inFlightRequests)
        {
            var requestLocation =
                new GeoCoordinate(
                    request.Longitude,
                    request.Latitude);

            var distance =
                requestedLocation.DistanceTo(
                    requestLocation);

            if (distance <=
                _options.LocationToleranceMeters)
            {
                return request;
            }
        }

        return null;
    }

    private WeatherRequest CreateInFlightRequest(
        double latitude,
        double longitude)
    {
        var task =
            FetchWeatherFromExternalApiAsync(
                latitude,
                longitude);

        return new WeatherRequest(
            latitude,
            longitude,
            task);
    }

    private async Task<string?> FetchWeatherFromExternalApiAsync(
        double latitude,
        double longitude)
    {
        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromMilliseconds(
                    _apiOptions.ApiTimeoutMilliseconds));

        try
        {
            var json =
                await _apiClient.GetWeatherAsync(
                    latitude,
                    longitude,
                    timeout.Token);

            if (IsValidResponse(json))
            {
                _cache.Set(
                    new WeatherCacheEntry(
                        Latitude: latitude,
                        Longitude: longitude,
                        RawJson: json,
                        CreatedAtUtc: DateTime.UtcNow));

                return json;
            }
        }
        catch (OperationCanceledException)
        {
            // External API timeout.
        }
        catch (Exception)
        {
            // External API failure.
        }

        // API failed -> try the cache again.
        var cached =
            _cache.FindNearby(
                latitude,
                longitude,
                _options.LocationToleranceMeters);

        return cached?.RawJson;
    }

    private async Task RemoveWhenCompletedAsync(
        WeatherRequest request)
    {
        await request.Task;

        lock (_requestLock)
        {
            _inFlightRequests.Remove(request);
        }
    }

    private static bool IsValidResponse(
        string? json)
    {
        return !string.IsNullOrWhiteSpace(json);
    }
}
