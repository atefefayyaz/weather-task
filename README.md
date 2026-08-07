# Vehicle Weather Service

A weather service application developed as a technical assignment.

The application retrieves weather information from an external weather provider, stores the latest available data, and provides a reliable fallback mechanism when the external service is unavailable.

## Technologies

- .NET 8 Web API
- C#
- SQLite
- REST API
- Dependency Injection
- In-Memory Cache
- SemaphoreSlim for concurrency control

---

## Architecture Overview

The application uses a separated gateway layer for communication with the external weather provider.

This design prevents the core application logic from being tightly coupled to a specific weather API provider. If the external API endpoint or provider changes in the future, only the gateway layer needs to be updated.

Project layers:

```
VehicleWeatherService
│
├── Interfaces
│   └── Application contracts and abstractions
│
├── Services
│   └── Business logic implementation
│
├── Database
│   └── SQLite access and persistence
│
├── Models
│   └── Application data models
│
└── Options
    └── Configuration models
```

## Gateway / Proxy Layer

The `CompanyWeatherGateway` project acts as a proxy layer between the application and the external weather provider.

Responsibilities of this layer:

- Encapsulate communication with the external weather API.
- Handle external API requests and responses.
- Prevent direct dependency on the external provider from the main application.
- Make it easier to replace or update the external weather provider in the future.

Project structure:

```text
CompanyWeatherGateway
│
├── Options
│   └── External API configuration models
│
├── API Client
│   └── External weather service communication
│
└── Program
    └── Gateway service configuration
```

The main application communicates with the gateway layer instead of directly calling the external weather service.

---

## Weather Data Flow

The application follows this flow when weather data is requested:

1. The application checks the in-memory cache first.
2. If valid cached data exists, it is returned immediately.
3. Cache entries are valid for 5 minutes.
4. If cached data is unavailable, a request is sent to the external weather API.
5. The received data is stored in:
   - SQLite database for persistence
   - In-memory cache for faster future requests

---

## External API Resilience

To handle external service failures:

- External weather API requests have a 3-second timeout.
- If the external API is unavailable or the request times out:
  - The application reads the latest available data from SQLite.
  - The stored data is returned as a fallback response.

This ensures the service remains available even when the external provider has problems.

---

## Concurrent API Request Handling

To prevent duplicate external API calls and reduce bandwidth consumption, the application uses `SemaphoreSlim` for concurrency control.

The request flow:

1. Multiple requests can enter the application simultaneously.
2. The cache is checked first.
3. If fresh data is unavailable, only one request can access the external weather API.
4. Other concurrent requests wait until the ongoing API request completes.
5. After receiving the response:
   - Data is saved to SQLite.
   - Cache is updated.
   - Waiting requests can use the latest result.

This approach prevents unnecessary API calls, reduces external service load, and improves overall performance.

---

## Database Storage Strategy

SQLite is used for persistent weather data storage.

To keep the database lightweight and always maintain the latest information:

- The application stores the latest weather record in SQLite.
- Before saving new data, the timestamp of the existing record is checked.
- Only newer weather data is stored.
- Older or outdated data is ignored.
- Previous unnecessary records are not maintained.

This guarantees that SQLite always contains the most recent available weather information and can be used as a reliable fallback source.

---

## Configuration

External weather API settings are configured through `appsettings.json`.

Example:

```json
{
  "ConnectionStrings": {
    "WeatherDatabase": "Data Source=weather.db"
   },
  "WeatherApi": {
    "BaseUrl": "YOUR_API_URL",
  }
}
```

---

## Running the Application

### Requirements

- .NET 8 SDK

### Run

```bash
dotnet restore
dotnet run
```

The SQLite database will be created automatically when the application starts.

---

## Key Design Decisions

- Separate gateway layer for external API communication
- Cache-first request strategy
- 5-minute in-memory caching
- SQLite persistence as a fallback mechanism
- 3-second external API timeout
- Single external API request using `SemaphoreSlim`
- Store only the newest weather information

---

## Notes

This project was created as part of a technical evaluation task.