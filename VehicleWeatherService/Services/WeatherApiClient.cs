using Microsoft.Extensions.Options;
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
    double longitude)
    {
        try
        {
            var url =
                  $"{_options.BaseUrl}" +
                  $"?latitude={latitude}" +
                  $"&longitude={longitude}";


            var response = await _httpClient.GetAsync(url);


            if (!response.IsSuccessStatusCode)
            {
                return null;
            }


            return await response.Content.ReadAsStringAsync();
        }
        catch (TaskCanceledException)
        {
            // Timeout
            return null;
        }
        catch
        {
            return null;
        }
    }
}