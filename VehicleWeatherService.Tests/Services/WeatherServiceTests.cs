using FluentAssertions;
using NSubstitute;
using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Models;
using VehicleWeatherService.Services;
using Xunit;

namespace VehicleWeatherService.Tests.Services;

public class WeatherServiceTests
{
    private readonly IWeatherRepository _repository;
    private readonly IWeatherApiClient _apiClient;
    private readonly IMemoryCacheService _cache;

    private readonly WeatherService _service;


    public WeatherServiceTests()
    {
        _repository = Substitute.For<IWeatherRepository>();
        _apiClient = Substitute.For<IWeatherApiClient>();
        _cache = Substitute.For<IMemoryCacheService>();

        _service = new WeatherService(
            _repository,
            _apiClient,
            _cache);
    }


    [Fact]
    public async Task GetCurrentWeatherAsync_Should_Return_From_Cache_When_Data_Exists()
    {
        // Arrange

        var json = "{\"temperature\":25}";

        _cache.Get()
              .Returns(json);


        // Act

        var result = await _service.GetCurrentWeatherAsync(
            50.0,
            10.0);


        // Assert

        result.Should()
              .Be(json);


        // API نباید صدا زده شود

        await _apiClient
            .DidNotReceive()
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>());


        // Database نباید خوانده شود

        await _repository
            .DidNotReceive()
            .GetCurrentAsync();


        // Database نباید ذخیره شود

        await _repository
            .DidNotReceive()
            .SaveCurrentAsync(
                Arg.Any<WeatherRecord>());
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_Should_Get_From_Api_Save_To_Database_And_Update_Cache()
    {
        // Arrange

        var json = "{\"temperature\":25}";


        // Cache is empty
        _cache.Get()
              .Returns((string?)null);


        // External API returns data
        _apiClient
            .GetWeatherAsync(50, 10)
            .Returns(json);



        // Act

        var result = await _service.GetCurrentWeatherAsync(
            50,
            10);



        // Assert


        // Return value should be API response

        result.Should()
              .Be(json);



        // API should be called once

        await _apiClient
            .Received(1)
            .GetWeatherAsync(
                50,
                10);



        // Data should be saved in database

        await _repository
            .Received(1)
            .SaveCurrentAsync(
                Arg.Any<WeatherRecord>());



        // Cache should be updated

        _cache
            .Received(1)
            .Set(json);



        // Database should not be read
        // because API was successful

        await _repository
            .DidNotReceive()
            .GetCurrentAsync();
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_Should_Return_From_Database_When_Api_Fails()
    {
        // Arrange

        var json = "{\"temperature\":20}";


        // Cache خالی است
        _cache.Get()
              .Returns((string?)null);


        // API خراب است
        _apiClient
            .GetWeatherAsync(50, 10)
            .Returns((string?)null);


        // Database آخرین داده را دارد
        _repository
            .GetCurrentAsync()
            .Returns(json);


        // Act

        var result = await _service.GetCurrentWeatherAsync(
            50,
            10);


        // Assert

        result.Should()
              .Be(json);


        await _repository
            .Received(1)
            .GetCurrentAsync();


        _cache
            .Received(1)
            .Set(json);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_Should_Return_Null_When_No_Data_Exists()
    {
        // Arrange

        // Cache خالی است
        _cache
            .Get()
            .Returns((string?)null);


        // API جواب نمی‌دهد
        _apiClient
            .GetWeatherAsync(50, 10)
            .Returns((string?)null);


        // Database هم داده ندارد
        _repository
            .GetCurrentAsync()
            .Returns((string?)null);



        // Act

        var result = await _service.GetCurrentWeatherAsync(
            50,
            10);



        // Assert

        result.Should()
              .BeNull();



        // باید API صدا خورده باشد

        await _apiClient
            .Received(1)
            .GetWeatherAsync(
                50,
                10);



        // باید از Database خوانده باشد

        await _repository
            .Received(1)
            .GetCurrentAsync();



        // چون چیزی پیدا نشده، نباید Cache آپدیت شود

        _cache
            .DidNotReceive()
            .Set(Arg.Any<string>());
    }
    [Fact]
    public async Task GetCurrentWeatherAsync_Should_Call_Api_Only_Once_When_Multiple_Requests_Arrive()
    {
        // Arrange

        var json = "{\"temperature\":25}";


        string? cachedValue = null;


        _cache
            .Get()
            .Returns(_ => cachedValue);


        _cache
            .When(x => x.Set(Arg.Any<string>()))
            .Do(x =>
            {
                cachedValue = x.Arg<string>();
            });



        _apiClient
            .GetWeatherAsync(50, 10)
            .Returns(async _ =>
            {
                await Task.Delay(100);

                return json;
            });



        // Act

        var tasks = Enumerable.Range(0, 10)
            .Select(_ =>
                _service.GetCurrentWeatherAsync(50, 10));


        await Task.WhenAll(tasks);



        // Assert

        await _apiClient
            .Received(1)
            .GetWeatherAsync(50, 10);
    }
}