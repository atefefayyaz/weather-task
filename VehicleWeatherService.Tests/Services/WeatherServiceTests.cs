using Microsoft.Extensions.Options;
using NSubstitute;
using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Models;
using VehicleWeatherService.Options;
using VehicleWeatherService.Services;
using Xunit;

namespace VehicleWeatherService.Tests.Services;

public sealed class WeatherServiceTests
{
    private readonly IWeatherApiClient _apiClient;
    private readonly IMemoryCacheService _cache;
    private readonly IOptions<WeatherOptions> _options;
    private readonly IOptions<WeatherApiOptions> _apiOptions;

    private readonly WeatherService _service;

    public WeatherServiceTests()
    {
        _apiClient =
            Substitute.For<IWeatherApiClient>();

        _cache =
            Substitute.For<IMemoryCacheService>();

        _options =
            Substitute.For<IOptions<WeatherOptions>>();

        _apiOptions =
            Substitute.For<IOptions<WeatherApiOptions>>();

        _options.Value.Returns(
            new WeatherOptions
            {
                RequestTimeoutSeconds = 3,
                LocationToleranceMeters = 100
            });

        _apiOptions.Value.Returns(
            new WeatherApiOptions
            {
                ApiTimeoutMilliseconds = 200
            });

        _service =
            new WeatherService(
                _apiClient,
                _cache,
                _options,
                _apiOptions);
    }

    [Fact]
    public async Task Cache_hit_should_return_cached_data_without_calling_api()
    {
        // Arrange

        const double latitude = 35.6892;
        const double longitude = 51.3890;

        const string cachedJson =
            """{"temperature":20}""";

        _cache
            .FindNearby(
                latitude,
                longitude,
                100)
            .Returns(
                new WeatherCacheEntry(
                    latitude,
                    longitude,
                    cachedJson,
                    DateTime.UtcNow));

        // Act

        var result =
            await _service.GetCurrentWeatherAsync(
                latitude,
                longitude,
                CancellationToken.None);

        // Assert

        Assert.Equal(
            cachedJson,
            result);

        await _apiClient
            .DidNotReceive()
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>());

        _cache
            .DidNotReceive()
            .Set(
                Arg.Any<WeatherCacheEntry>());
    }

    [Fact]
    public async Task Successful_api_should_return_data_and_update_cache()
    {
        // Arrange

        const double latitude = 35.6892;
        const double longitude = 51.3890;

        const string expectedJson =
            """{"temperature":25}""";

        _cache
            .FindNearby(
                latitude,
                longitude,
                100)
            .Returns((WeatherCacheEntry?)null);

        _apiClient
            .GetWeatherAsync(
                latitude,
                longitude,
                Arg.Any<CancellationToken>())
            .Returns(expectedJson);

        // Act

        var result =
            await _service.GetCurrentWeatherAsync(
                latitude,
                longitude,
                CancellationToken.None);

        // Assert

        Assert.Equal(
            expectedJson,
            result);

        await _apiClient
            .Received(1)
            .GetWeatherAsync(
                latitude,
                longitude,
                Arg.Any<CancellationToken>());

        _cache
            .Received(1)
            .Set(
                Arg.Is<WeatherCacheEntry>(
                    x =>
                        x.Latitude == latitude &&
                        x.Longitude == longitude &&
                        x.RawJson == expectedJson));
    }

    [Fact]
    public async Task Failed_api_should_return_cached_data()
    {
        // Arrange

        const double latitude = 35.6892;
        const double longitude = 51.3890;

        const string cachedJson =
            """{"temperature":20}""";

        var cachedEntry =
            new WeatherCacheEntry(
                latitude,
                longitude,
                cachedJson,
                DateTime.UtcNow);

        // اولین lookup خالی است.
        // lookup دوم برای fallback داده دارد.
        _cache
            .FindNearby(
                latitude,
                longitude,
                100)
            .Returns(
                (WeatherCacheEntry?)null,
                cachedEntry);

        _apiClient
            .GetWeatherAsync(
                latitude,
                longitude,
                Arg.Any<CancellationToken>())
            .Returns((string?)null);

        // Act

        var result =
            await _service.GetCurrentWeatherAsync(
                latitude,
                longitude,
                CancellationToken.None);

        // Assert

        Assert.Equal(
            cachedJson,
            result);

        await _apiClient
            .Received(1)
            .GetWeatherAsync(
                latitude,
                longitude,
                Arg.Any<CancellationToken>());

        _cache
            .Received(2)
            .FindNearby(
                latitude,
                longitude,
                100);

        _cache
            .DidNotReceive()
            .Set(
                Arg.Any<WeatherCacheEntry>());
    }

    [Fact]
    public async Task Failed_api_and_empty_cache_should_return_null()
    {
        // Arrange

        const double latitude = 35.6892;
        const double longitude = 51.3890;

        _cache
            .FindNearby(
                latitude,
                longitude,
                100)
            .Returns((WeatherCacheEntry?)null);

        _apiClient
            .GetWeatherAsync(
                latitude,
                longitude,
                Arg.Any<CancellationToken>())
            .Returns((string?)null);

        // Act

        var result =
            await _service.GetCurrentWeatherAsync(
                latitude,
                longitude,
                CancellationToken.None);

        // Assert

        Assert.Null(result);

        await _apiClient
            .Received(1)
            .GetWeatherAsync(
                latitude,
                longitude,
                Arg.Any<CancellationToken>());

        _cache
            .Received(2)
            .FindNearby(
                latitude,
                longitude,
                100);

        _cache
            .DidNotReceive()
            .Set(
                Arg.Any<WeatherCacheEntry>());
    }

    [Fact]
    public async Task Api_timeout_and_empty_cache_should_return_null()
    {
        // Arrange

        const double latitude = 35.6892;
        const double longitude = 51.3890;

        _cache
            .FindNearby(
                latitude,
                longitude,
                100)
            .Returns((WeatherCacheEntry?)null);

        _apiClient
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>())
            .Returns(async callInfo =>
            {
                var token =
                    callInfo.Arg<CancellationToken>();

                await Task.Delay(
                    TimeSpan.FromSeconds(5),
                    token);

                return """{"temperature":25}""";
            });

        // Act

        var result =
            await _service.GetCurrentWeatherAsync(
                latitude,
                longitude,
                CancellationToken.None);

        // Assert

        Assert.Null(result);

        await _apiClient
            .Received(1)
            .GetWeatherAsync(
                latitude,
                longitude,
                Arg.Any<CancellationToken>());

        _cache
            .DidNotReceive()
            .Set(
                Arg.Any<WeatherCacheEntry>());
    }

    [Fact]
    public async Task Concurrent_requests_should_execute_only_one_api_call()
    {
        // Arrange

        const double latitude = 35.6892;
        const double longitude = 51.3890;

        const string expectedJson =
            """{"temperature":25}""";

        var apiCallCount = 0;

        _cache
            .FindNearby(
                Arg.Any<double>(),
                Arg.Any<double>(),
                100)
            .Returns((WeatherCacheEntry?)null);

        var apiStarted =
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        var releaseApi =
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        _apiClient
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>())
            .Returns(async _ =>
            {
                Interlocked.Increment(
                    ref apiCallCount);

                apiStarted.SetResult(true);

                await releaseApi.Task;

                return expectedJson;
            });

        // Act

        var tasks =
            Enumerable
                .Range(0, 10)
                .Select(_ =>
                    _service.GetCurrentWeatherAsync(
                        latitude,
                        longitude,
                        CancellationToken.None))
                .ToArray();

        await apiStarted.Task;

        releaseApi.SetResult(true);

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

        Assert.Equal(
            1,
            apiCallCount);

        await _apiClient
            .Received(1)
            .GetWeatherAsync(
                latitude,
                longitude,
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Client_cancellation_should_not_cancel_shared_flight()
    {
        // Arrange

        const double latitude = 35.6892;
        const double longitude = 51.3890;

        const string expectedJson =
            """{"temperature":25}""";

        _cache
            .FindNearby(
                Arg.Any<double>(),
                Arg.Any<double>(),
                100)
            .Returns((WeatherCacheEntry?)null);

        var apiStarted =
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        var releaseApi =
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        _apiClient
            .GetWeatherAsync(
                latitude,
                longitude,
                Arg.Any<CancellationToken>())
            .Returns(async _ =>
            {
                apiStarted.SetResult(true);

                await releaseApi.Task;

                return expectedJson;
            });

        using var firstCancellation =
            new CancellationTokenSource();

        // Act

        // Client اول
        var firstRequest =
            _service.GetCurrentWeatherAsync(
                latitude,
                longitude,
                firstCancellation.Token);

        // مطمئن می‌شویم API شروع شده است.
        await apiStarted.Task;

        // Client دوم قبل از اتمام API وارد می‌شود.
        var secondRequest =
            _service.GetCurrentWeatherAsync(
                latitude,
                longitude,
                CancellationToken.None);

        // Client اول لغو می‌شود.
        firstCancellation.Cancel();

        // Client اول باید فقط انتظار خودش را لغو کند.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await firstRequest);

        // API مشترک هنوز باید ادامه داشته باشد.
        releaseApi.SetResult(true);

        // Client دوم باید نتیجه همان API Call را دریافت کند.
        var secondResult =
            await secondRequest;

        // Assert

        Assert.Equal(
            expectedJson,
            secondResult);

        // فقط یک API Call باید انجام شده باشد.
        await _apiClient
            .Received(1)
            .GetWeatherAsync(
                latitude,
                longitude,
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Request_within_tolerance_should_share_same_flight()
    {
        // Arrange

        const double firstLatitude = 35.6892;
        const double firstLongitude = 51.3890;

        const double secondLatitude = 35.6895;
        const double secondLongitude = 51.3891;

        const string expectedJson =
            """{"temperature":25}""";

        var apiCallCount = 0;

        _cache
            .FindNearby(
                Arg.Any<double>(),
                Arg.Any<double>(),
                100)
            .Returns((WeatherCacheEntry?)null);

        var apiStarted =
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        var releaseApi =
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        _apiClient
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>())
            .Returns(async _ =>
            {
                Interlocked.Increment(
                    ref apiCallCount);

                apiStarted.SetResult(true);

                await releaseApi.Task;

                return expectedJson;
            });

        // Act

        var firstRequest =
            _service.GetCurrentWeatherAsync(
                firstLatitude,
                firstLongitude,
                CancellationToken.None);

        await apiStarted.Task;

        var secondRequest =
            _service.GetCurrentWeatherAsync(
                secondLatitude,
                secondLongitude,
                CancellationToken.None);

        releaseApi.SetResult(true);

        var results =
            await Task.WhenAll(
                firstRequest,
                secondRequest);

        // Assert

        Assert.Equal(
            expectedJson,
            results[0]);

        Assert.Equal(
            expectedJson,
            results[1]);

        Assert.Equal(
            1,
            apiCallCount);

        await _apiClient
            .Received(1)
            .GetWeatherAsync(
                Arg.Any<double>(),
                Arg.Any<double>(),
                Arg.Any<CancellationToken>());
    }
}
