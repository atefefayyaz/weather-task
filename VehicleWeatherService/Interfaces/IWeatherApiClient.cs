namespace VehicleWeatherService.Interfaces
{
    public interface IWeatherApiClient
    {
        Task<string?> GetWeatherAsync(
    double latitude,
    double longitude,CancellationToken cancellationToken);
    }
}