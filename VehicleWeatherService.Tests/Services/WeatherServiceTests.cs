using Microsoft.Extensions.Options;
using NSubstitute;
using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Options;
using VehicleWeatherService.Services;
using Xunit;
using MicrosoftOptions =
    Microsoft.Extensions.Options.Options;


namespace VehicleWeatherService.Tests.Services;

public sealed class WeatherServiceTests
{
    private readonly IWeatherApiClient _apiClient;
    private readonly IMemoryCacheService _cache;
    private readonly IOptions<WeatherOptions> _options;

    private readonly WeatherService _service;

    public WeatherServiceTests()
    {
        _apiClient =
            Substitute.For<IWeatherApiClient>();

        _cache =
            Substitute.For<IMemoryCacheService>();

        _options =
            MicrosoftOptions.Create(
                new WeatherOptions
                {
                    FlightTimeoutSeconds = 3
                });

        _service =
            new WeatherService(
                _apiClient,
                _cache,
                _options);
    }


    [Fact]
    public async Task Concurrent_requests_should_execute_only_one_api_call()
    {
        // Arrange

        const string expectedJson =
            """{"temperature":25}""";

        var apiCallCount = 0;

        _apiClient
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>())
            .Returns(async _ =>
            {
                Interlocked.Increment(
                    ref apiCallCount);

                // شبیه‌سازی API واقعی
                await Task.Delay(500);

                return expectedJson;
            });

        // Act

        var tasks =
            Enumerable
                .Range(0, 10)
                .Select(_ =>
                    _service.GetCurrentWeatherAsync(
                        35.6892,
                        51.3890))
                .ToArray();

        var results =
            await Task.WhenAll(tasks);

        // Assert

        Assert.Equal(
            10,
            results.Length);

        Assert.All(
            results,
            result =>
                Assert.Equal(
                    expectedJson,
                    result));

        // فقط یک Flight اجرا شده
        Assert.Equal(
            1,
            apiCallCount);

        await _apiClient
            .Received(1)
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>());

        // نتیجه موفق باید در Cache ذخیره شده باشد
        _cache
            .Received(1)
            .Set(expectedJson);
    }


    [Fact]
    public async Task Failed_api_should_return_cached_value()
    {
        // Arrange

        const string cachedJson =
            """{"temperature":20}""";

        _apiClient
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>())
            .Returns((string?)null);

        _cache
            .Get()
            .Returns(cachedJson);

        // Act

        var result =
            await _service.GetCurrentWeatherAsync(
                35.6892,
                51.3890);

        // Assert

        Assert.Equal(
            cachedJson,
            result);

        // API یک بار صدا زده شده
        await _apiClient
            .Received(1)
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>());

        // Cache فقط برای fallback خوانده شده
        _cache
            .Received(1)
            .Get();

        // چون API موفق نشده، چیزی در Cache نوشته نمی‌شود
        _cache
            .DidNotReceive()
            .Set(Arg.Any<string>());
    }


    [Fact]
    public async Task Successful_api_should_write_result_to_cache()
    {
        // Arrange

        const string expectedJson =
            """{"temperature":25}""";

        _apiClient
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>())
            .Returns(expectedJson);

        // Act

        var result =
            await _service.GetCurrentWeatherAsync(
                35.6892,
                51.3890);

        // Assert

        Assert.Equal(
            expectedJson,
            result);

        _cache
            .Received(1)
            .Set(expectedJson);

        // در حالت موفق نباید Cache را بخواند
        _cache
            .DidNotReceive()
            .Get();
    }


    [Fact]
    public async Task Request_after_completed_flight_should_start_new_api_call()
    {
        // Arrange

        const string expectedJson =
            """{"temperature":25}""";

        var apiCallCount = 0;

        _apiClient
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                Interlocked.Increment(
                    ref apiCallCount);

                return Task.FromResult<string?>(
                    expectedJson);
            });

        // Act

        var firstResult =
            await _service.GetCurrentWeatherAsync(
                35.6892,
                51.3890);

        var secondResult =
            await _service.GetCurrentWeatherAsync(
                35.6892,
                51.3890);

        // Assert

        Assert.Equal(
            expectedJson,
            firstResult);

        Assert.Equal(
            expectedJson,
            secondResult);

        // چون Cache قبل از Flight چک نمی‌شود،
        // درخواست دوم باید API را دوباره صدا بزند.
        Assert.Equal(
            2,
            apiCallCount);

        await _apiClient
            .Received(2)
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>());

        // هر دو نتیجه موفق در Cache نوشته می‌شوند
        _cache
            .Received(2)
            .Set(expectedJson);
    }
}
