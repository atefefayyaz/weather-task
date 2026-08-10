using Microsoft.Extensions.Options;
using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Options;

namespace VehicleWeatherService.Services;

public sealed class WeatherService : IWeatherService
{
    private readonly IWeatherApiClient _apiClient;
    private readonly IMemoryCacheService _cache;
    private readonly WeatherOptions _options;

    private readonly object _flightLock = new();

    private Lazy<Task<string?>>? _currentFlight;

    public WeatherService(
        IWeatherApiClient apiClient,
        IMemoryCacheService cache,
        IOptions<WeatherOptions> options)
    {
        _apiClient = apiClient;
        _cache = cache;
        _options = options.Value;
    }

    public async Task<string?> GetCurrentWeatherAsync(
        double latitude,
        double longitude)
    {
        Lazy<Task<string?>> flight;

        lock (_flightLock)
        {
            if (_currentFlight is null)
            {
                _currentFlight =
                    new Lazy<Task<string?>>(
                        () => ExecuteFlightAsync(
                            latitude,
                            longitude));
            }

            flight = _currentFlight;
        }

        return await flight.Value;
    }

    private async Task<string?> ExecuteFlightAsync(double latitude, double longitude)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_options.FlightTimeoutSeconds));

        try
        {
            var json =
                await _apiClient.GetWeatherAsync(
                    latitude,
                    longitude,
                    timeout.Token);

            if (json is not null)
            {
                _cache.Set(json);

                return json;
            }
        }
        catch (OperationCanceledException)
        {

        }
        catch
        {
        }
        finally
        {
            lock (_flightLock)
            {
                _currentFlight = null;
            }
        }
        return _cache.Get();
    }
}
