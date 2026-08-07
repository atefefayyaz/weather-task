using Microsoft.Data.Sqlite;
using VehicleWeatherService.Interfaces;
using VehicleWeatherService.Models;

namespace VehicleWeatherService.Database;

public sealed class SqliteWeatherRepository : IWeatherRepository
{
    private readonly ISqliteConnectionFactory _factory;

    public SqliteWeatherRepository(
        ISqliteConnectionFactory factory)
    {
        _factory = factory;
    }


    public async Task<string?> GetCurrentAsync()
    {
        await using var connection = _factory.CreateConnection();

        await connection.OpenAsync();

        var command = connection.CreateCommand();

        command.CommandText =
        """
        SELECT 
            Id,
            RawJson
        FROM LatestWeather
        WHERE Id = 1;
        """;


        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return null;

        return reader.GetString(1);
        //return new WeatherRecord
        //{
        //    Id = reader.GetInt32(0),
        //    RawJson = reader.GetString(1),
        //    WeatherTime = DateTime.Parse(reader.GetString(2)),
        //    UpdatedAt = DateTime.Parse(reader.GetString(3))
        //};
    }

    public async Task SaveCurrentAsync(
     WeatherRecord weather)
    {
        await using var connection =
            _factory.CreateConnection();

        await connection.OpenAsync();


        await using var command =
            connection.CreateCommand();


        command.CommandText =
        """
    INSERT INTO LatestWeather
    (
        Id,
        RawJson,
        UpdatedAt
    )
    VALUES
    (
        1,
        $rawJson,
        $updatedAt
    )
    ON CONFLICT(Id)
    DO UPDATE SET

        RawJson = excluded.RawJson,
        UpdatedAt = excluded.UpdatedAt
    WHERE excluded.UpdatedAt > LatestWeather.UpdatedAt;
    """;


        command.Parameters.AddWithValue(
            "$rawJson",
            weather.RawJson);


        command.Parameters.AddWithValue(
            "$updatedAt",
            weather.UpdatedAt.ToString("O"));


        await command.ExecuteNonQueryAsync();
    }
}