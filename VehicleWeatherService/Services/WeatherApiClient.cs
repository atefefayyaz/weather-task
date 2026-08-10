using Microsoft.Extensions.Options;
using System;
using System.Threading;
using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Options;

namespace VehicleWeatherService.Services;

public sealed class WeatherApiClient : IWeatherApiClient
{
    private readonly HttpClient _httpClient;
    private readonly WeatherApiOptions _options;

    public WeatherApiClient(
        HttpClient httpClient,
        IOptions<WeatherApiOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<string?> GetWeatherAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        try
        {
            var url =
                $"{_options.BaseUrl}" +
                $"?latitude={latitude}" +
                $"&longitude={longitude}";

            using var response =
                await _httpClient.GetAsync(
                    url,
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content
                .ReadAsStringAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // timeout
            return null;
        }
        catch
        {
            return null;
        }
    }
}
