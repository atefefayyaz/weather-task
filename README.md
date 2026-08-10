# Vehicle Weather Service

A lightweight and fault-tolerant weather service designed for an autonomous vehicle system.

The service retrieves weather data from an external provider through a dedicated **Proxy/Gateway layer**, caches successful responses, and coordinates concurrent requests to avoid unnecessary external API calls.

## Tech Stack

* .NET 8 Web API
* C#
* REST API
* Dependency Injection
* HttpClient
* In-Memory Cache
* Ngb.Geographic
* xUnit
* NSubstitute

## Architecture

The solution is divided into two main parts:

```text
VehicleWeatherService
│
├── Interfaces
├── Services
├── Models
└── Options

CompanyWeatherGateway
│
├── API Client
├── Options
└── Program
```

### Proxy / Gateway Layer

`CompanyWeatherGateway` acts as a boundary between the main application and the external weather provider.

The main application communicates with the gateway through `IWeatherApiClient` instead of directly depending on the external weather API.

This keeps the core service independent from the external provider and makes it easier to replace the provider in the future.

## Request Flow

```text
Client
  ↓
VehicleWeatherService
  ↓
Cache lookup
  ├── Hit → Return cached JSON
  │
  └── Miss
       ↓
  In-flight request lookup
       ├── Found → Reuse existing Task
       │
       └── Not found
            ↓
       CompanyWeatherGateway
            ↓
       External Weather API
            ↓
       Success
         ├── Store raw JSON in cache
         └── Return JSON
       
       Failure / Timeout
         ↓
       Check cache again
         ├── Data exists → Return cached JSON
         └── No data → Return null
```

Requests for nearby locations can reuse the same in-flight request. Requests for different locations can run independently.

## Timeout & Failure Handling

Communication with the external weather API uses a configurable timeout.

The service follows these rules:

* **Successful API request:** raw JSON is stored in the cache and returned to the client.
* **API failure or timeout:** the cache is checked again.
* **Cached data exists:** the latest available cached JSON is returned.
* **No cached data exists:** `null` is returned.
* Failed API requests never overwrite valid cached data.

Client-side cancellation only cancels that client's wait. It does not cancel the shared in-flight request used by other clients.

## Raw JSON

Weather responses are handled as raw JSON strings.

The service does not deserialize or modify the external response before returning it to the client.

Cached weather data is represented by:

```csharp
public sealed record WeatherCacheEntry(
    double Latitude,
    double Longitude,
    string RawJson,
    DateTime CreatedAtUtc);
```

This preserves the original JSON response as received from the external provider.

## Configuration

Example configuration:

```json
{
  "Weather": {
    "RequestTimeoutSeconds": 3,
    "LocationToleranceMeters": 100
  },
  "WeatherApi": {
    "BaseUrl": "http://localhost:5063/weather",
    "ApiTimeoutMilliseconds": 2500
  }
}
```

The exact values can be adjusted through configuration without changing the service implementation.

## Concurrency Control

The service keeps track of active requests using in-flight `WeatherRequest` instances.

When multiple clients request weather for the same or nearby location while an external request is already running, they reuse the same `Task`.

This prevents duplicate calls to the external weather provider.

Once the shared request completes, it is removed from the list of active requests.

## Testing

Unit tests are implemented using **xUnit** and **NSubstitute**.

The tests cover the main service behaviors:

* Cache hit
* Successful API request
* Cache update after successful API response
* API failure with cached fallback
* API failure with empty cache
* API timeout with empty cache
* Concurrent requests
* Prevention of duplicate API calls
* Client cancellation without cancelling the shared request
* Reusing in-flight requests for nearby locations

Run the tests with:

```bash
dotnet test
```

## Running the Application

### Requirements

* .NET 8 SDK

### Run

```bash
dotnet restore
dotnet run
```

The main application and gateway should be started according to their respective project configurations.

## Design Goals

* **Simple** — KISS-oriented implementation
* **Fault tolerant** — handles API failures and timeouts gracefully
* **Efficient** — prevents unnecessary duplicate API calls
* **Provider independent** — external communication is isolated behind the gateway
* **Predictable** — failures return cached data when available, otherwise `null`
* **Raw data preservation** — external JSON is returned without modifying its structure
* **Concurrency aware** — concurrent requests for nearby locations can share one external request
