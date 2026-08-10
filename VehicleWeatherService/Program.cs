using Microsoft.Extensions.Options;
using System.Text.Json.Serialization;
using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Middleware;
using VehicleWeatherService.Options;
using VehicleWeatherService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMemoryCache();

builder.Services.Configure<WeatherApiOptions>(
    builder.Configuration.GetSection("WeatherApi"));

builder.Services.Configure<WeatherOptions>(
    builder.Configuration.GetSection("Weather"));

// Dependency Injection

builder.Services.AddSingleton<IWeatherService, WeatherService>();

builder.Services.AddSingleton<IMemoryCacheService, MemoryCacheService>();

builder.Services.AddSingleton<IWeatherApiClient, WeatherApiClient>();

builder.Services.AddHttpClient<IWeatherApiClient, WeatherApiClient>(
    (serviceProvider, client) =>
    {
        var options = serviceProvider
            .GetRequiredService<IOptions<WeatherApiOptions>>()
            .Value;


        client.BaseAddress = new Uri(options.BaseUrl);

        //client.Timeout = TimeSpan.FromSeconds(3);
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/weather",
    async (
        double latitude,
        double longitude,
        IWeatherService service,
        IOptions<WeatherOptions> options,
        CancellationToken cancellationToken) =>
    {
        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeout.CancelAfter(
            TimeSpan.FromSeconds(
                options.Value.RequestTimeoutSeconds));

        var result =
            await service.GetCurrentWeatherAsync(
                latitude,
                longitude,
                timeout.Token);

        return Results.Content(
             result ?? null,
             "application/json");
    });

app.Run();