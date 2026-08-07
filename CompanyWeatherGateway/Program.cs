using CompanyWeatherGateway.Options;
using Microsoft.Extensions.Options;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<WeatherApiOptions>(
    builder.Configuration.GetSection("WeatherApi"));

builder.Services.AddHttpClient();

var app = builder.Build();

app.MapGet("/weather", async (
    double latitude,
    double longitude,
    IHttpClientFactory httpClientFactory,
    IOptions<WeatherApiOptions> options) =>
{
    var client = httpClientFactory.CreateClient();

    var url =
        $"{options.Value.BaseUrl}" +
        $"?latitude={latitude}" +
        $"&longitude={longitude}" +
        $"&hourly=temperature_2m";

    try
    {
        var response = await client.GetAsync(url);

        var content = await response.Content.ReadAsStringAsync();

        return Results.Content(
            content,
            response.Content.Headers.ContentType?.ToString() ?? "application/json",
            statusCode: (int)response.StatusCode);
    }
    catch
    {
        return Results.StatusCode(503);
    }
});

app.Run();

