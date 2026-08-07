using Microsoft.Data.Sqlite;
using VehicleWeatherService.Interfaces;

namespace VehicleWeatherService.Database;

public sealed class SqliteConnectionFactory : ISqliteConnectionFactory
{
    private readonly string _connectionString;

    public SqliteConnectionFactory(IConfiguration configuration)
    {
        _connectionString =
            configuration.GetConnectionString("WeatherDatabase")
            ?? throw new InvalidOperationException("Database connection string is missing.");
    }

    public SqliteConnection CreateConnection()
    {
        return new SqliteConnection(_connectionString);
    }
}