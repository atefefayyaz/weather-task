using Microsoft.Data.Sqlite;

namespace VehicleWeatherService.Interfaces;

public interface ISqliteConnectionFactory
{
    SqliteConnection CreateConnection();
}