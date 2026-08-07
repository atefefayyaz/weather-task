using Microsoft.Data.Sqlite;
using VehicleWeatherService.Interfaces;

namespace VehicleWeatherService.Database;

public sealed class DatabaseInitializer
{
    private readonly ISqliteConnectionFactory _connectionFactory;

    public DatabaseInitializer(
        ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }
    public async Task InitializeAsync()
    {
        await using var connection = _connectionFactory.CreateConnection();

        await connection.OpenAsync();

        var command = connection.CreateCommand();

        command.CommandText =
        """
        PRAGMA journal_mode=WAL;
        PRAGMA busy_timeout=5000;

        CREATE TABLE IF NOT EXISTS LatestWeather
        (
            Id INTEGER PRIMARY KEY CHECK(Id = 1),

            RawJson TEXT NOT NULL,

            UpdatedAt TEXT NOT NULL
        );
        """;

        await command.ExecuteNonQueryAsync();
    }
}