using Microsoft.Extensions.Options;
using System.Text.Json.Serialization;
using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Database;
using VehicleWeatherService.Options;
using VehicleWeatherService.Services;

var builder = WebApplication.CreateBuilder(args);

// Dependency Injection

builder.Services.Configure<WeatherApiOptions>(
    builder.Configuration.GetSection("WeatherApi"));

builder.Services.AddSingleton<ISqliteConnectionFactory, SqliteConnectionFactory>();

builder.Services.AddSingleton<IWeatherRepository, SqliteWeatherRepository>();

builder.Services.AddSingleton<IWeatherService, WeatherService>();

builder.Services.AddSingleton<IMemoryCacheService, MemoryCacheService>();

builder.Services.AddMemoryCache();

builder.Services.AddSingleton<IWeatherApiClient, WeatherApiClient>();

builder.Services.AddSingleton<DatabaseInitializer>();

builder.Services.AddHttpClient<IWeatherApiClient, WeatherApiClient>(
    (serviceProvider, client) =>
    {
        var options = serviceProvider
            .GetRequiredService<IOptions<WeatherApiOptions>>()
            .Value;


        client.BaseAddress = new Uri(options.BaseUrl);

        //client.Timeout = TimeSpan.FromSeconds(3);
    });

var app = builder.Build();


var initializer = app.Services
    .GetRequiredService<DatabaseInitializer>();

await initializer.InitializeAsync();

app.MapGet("/weather",
    async (
        double latitude,
        double longitude,
        IWeatherService service) =>
    {
        var result =
            await service.GetCurrentWeatherAsync(
                latitude,
                longitude);


        return result == null
            ? Results.NoContent()
            : Results.Content(
                result,
                "application/json");
    });

app.Run();

