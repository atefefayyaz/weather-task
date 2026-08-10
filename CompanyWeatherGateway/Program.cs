using CompanyWeatherGateway.Options;
using Microsoft.Extensions.Options;
using System;
using System.Text.Json.Serialization;
using System.Threading;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<WeatherApiOptions>(
    builder.Configuration.GetSection("WeatherApi"));

builder.Services.AddHttpClient();


var app = builder.Build();

//app.MapGet("/weather", async (
//    double latitude,
//    double longitude,
//    CancellationToken cancellationToken,
//    IHttpClientFactory httpClientFactory,
//    IOptions<WeatherApiOptions> options,
//    ILogger<Program> logger) =>
//{
//    var client = httpClientFactory.CreateClient();

//    var url =
//        $"{options.Value.BaseUrl}" +
//        $"?latitude={latitude}" +
//        $"&longitude={longitude}" +
//        $"&hourly=temperature_2m";

//    try
//    {
//        var response = await client.GetAsync(url, cancellationToken);

//        var content = await response.Content.ReadAsStringAsync(cancellationToken);

//        return Results.Content(
//            content,
//            response.Content.Headers.ContentType?.ToString() ?? "application/json",
//            statusCode: (int)response.StatusCode);
//    }
//    catch(Exception ex)
//    {
//        return Results.StatusCode(503);
//    }
//});

app.MapGet("/weather", async (
    double latitude,
    double longitude,
    CancellationToken cancellationToken,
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
        var response = await client.GetAsync(
            url,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return Results.Content(null, "application/json");
        }

        var content =
            await response.Content.ReadAsStringAsync(
                cancellationToken);

        return Results.Content(
            content,
            response.Content.Headers.ContentType?.ToString()
                ?? "application/json");
    }
    catch (OperationCanceledException)
    {
        return Results.Content(null, "application/json");
    }
    catch
    {
        return Results.Content(null, "application/json");
    }
});


app.Run();

