# Tech Topic Radar

ASP.NET Core Web API (.NET 10) that searches a technology topic in GitHub, Hacker News and NewsAPI in parallel and returns one combined list that can be filtered, sorted and paged.

## Features

- Parallel calls to three external APIs, with retries, timeouts and a circuit breaker
- Fallback to the last successful result when a source is unavailable
- In-memory caching
- Filtering by category and date; sorting by date, relevance, popularity or source
- Request statistics per API, grouped into performance buckets
- Background service that logs performance anomalies
- JWT bearer authentication

## Getting started

### Prerequisites

- .NET 10 SDK
- A NewsAPI key (optional, free at https://newsapi.org)

### Secrets

Secrets are stored with .NET user secrets and are never committed.

| Key | Required | Notes |
|---|---|---|
| `Jwt:SigningKey` | Yes | At least 32 bytes |
| `DemoUser:Password` | Yes | Password of the demo user |
| `ExternalApis:News:ApiKey` | No | Without it, News reports `NotConfigured` and the other sources still work |
| `ExternalApis:GitHub:ApiKey` | No | Only raises GitHub's rate limit |

PowerShell:

```powershell
$bytes = New-Object byte[] 48
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Jwt:SigningKey" ([Convert]::ToBase64String($bytes)) --project TechTopicRadar.Api
dotnet user-secrets set "DemoUser:Password" "<password>" --project TechTopicRadar.Api
dotnet user-secrets set "ExternalApis:News:ApiKey" "<key>" --project TechTopicRadar.Api
```

Bash:

```bash
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project TechTopicRadar.Api
dotnet user-secrets set "DemoUser:Password" "<password>" --project TechTopicRadar.Api
dotnet user-secrets set "ExternalApis:News:ApiKey" "<key>" --project TechTopicRadar.Api
```

### Run

```bash
dotnet run --project TechTopicRadar.Api --launch-profile https
```

API reference: https://localhost:7107/scalar

`TechTopicRadar.Api.http` contains a request for every endpoint. It reads the password from the `DemoUser__Password` environment variable.

### Test

```bash
dotnet test
```

The tests need no network access and no secrets.

## Authentication

```http
POST /api/auth/token
Content-Type: application/json

{ "username": "demo", "password": "<password>" }
```

```json
{ "accessToken": "<token>", "expiresAt": "2026-12-13T22:44:29+00:00" }
```

Send the token as `Authorization: Bearer <token>`. It is valid for 60 minutes. The token endpoint allows 5 requests per minute per client address.

## Endpoints

| Method | Path | Auth | Responses |
|---|---|---|---|
| POST | `/api/auth/token` | No | 200, 400, 401, 429 |
| GET | `/api/aggregation` | Yes | 200, 400, 401, 503 |
| GET | `/api/statistics` | Yes | 200, 401 |
| GET | `/health` | No | 200 |

Errors are returned as problem details (`application/problem+json`).

### GET /api/aggregation

| Parameter | Default | Description |
|---|---|---|
| `topic` | required | 2 to 100 characters |
| `category` | all | `Code`, `Discussion` or `News` |
| `from`, `to` | none | ISO 8601 dates, inclusive, UTC |
| `sortBy` | `Date` | `Date`, `Relevance`, `Popularity` or `Source` |
| `descending` | `true` | Sort direction |
| `page` | 1 | Page number |
| `pageSize` | 20 | 1 to 100 |

Example: `GET /api/aggregation?topic=docker&category=Code&sortBy=Popularity`

```json
{
  "items": [
    {
      "source": "GitHub",
      "category": "Code",
      "title": "docker/compose",
      "description": "Define and run multi-container applications with Docker",
      "url": "https://github.com/docker/compose",
      "date": "2014-12-18T14:08:23+00:00",
      "popularity": 35000,
      "relevance": 1
    }
  ],
  "sources": [
    { "name": "GitHub", "status": "Live", "itemCount": 30, "durationMs": 181, "error": null },
    { "name": "HackerNews", "status": "Cached", "itemCount": 30, "durationMs": 0, "error": null },
    { "name": "News", "status": "Failed", "itemCount": 0, "durationMs": 10006, "error": "Timeout" }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 28,
  "generatedAt": "2026-12-13T21:43:53+00:00"
}
```

Source `status` values:

| Status | Meaning |
|---|---|
| `Live` | Fetched from the API |
| `Cached` | Served from the cache |
| `Stale` | The API failed; the last successful result is returned |
| `Failed` | The API failed and no earlier result exists |
| `NotConfigured` | The API key is missing |

The endpoint returns 503 only when every source is `Failed` or `NotConfigured`.

### GET /api/statistics

```json
{
  "apis": [
    {
      "name": "GitHub",
      "totalRequests": 5,
      "failedRequests": 1,
      "averageResponseMs": 176.6,
      "buckets": {
        "fast": { "requestCount": 2, "averageResponseMs": 88 },
        "average": { "requestCount": 2, "averageResponseMs": 147.5 },
        "slow": { "requestCount": 1, "averageResponseMs": 412 }
      }
    }
  ],
  "generatedAt": "2026-12-13T21:43:53+00:00"
}
```

Buckets: fast < 100 ms, average 100–200 ms, slow > 200 ms. Every outgoing HTTP request is counted, including retries. Results served from the cache are not.

## Configuration

All settings are in `TechTopicRadar.Api/appsettings.json` and are validated at startup.

| Section | Default |
|---|---|
| `ExternalApis:{Name}:Resilience` | 3 s per attempt, 2 retries, 12 s total, circuit breaker |
| `Cache` | Fresh for 5 minutes, stale copy kept for 24 hours, 1000 entries |
| `Statistics` | Bucket thresholds 100 ms and 200 ms |
| `PerformanceMonitor` | Checks every minute; warns when the last 5 minutes are more than 50% slower than the overall average |
| `Jwt` | Token lifetime 60 minutes |
| `TokenRateLimit` | 5 requests per 60 seconds |

## Design

Request flow:

```
AggregationController
  -> AggregationService     calls all sources in parallel (Task.WhenAll)
    -> SourceFetcher        cache and fallback per source
      -> IExternalApiClient HTTP call with retries, timeout, circuit breaker and timing
    -> ResultShaper         relevance, filtering, sorting, paging
```

- **Adding an API:** implement `IExternalApiClient`, add an options class and a configuration section, and register it with one `AddExternalApi<TClient, TOptions>()` line in `Program.cs`.
- **Relevance:** the share of the topic's words found in the title; a word found only in the description counts half. Items with no match are dropped.
- **Statistics:** a `DelegatingHandler` times every HTTP attempt. Data is kept in a `ConcurrentDictionary` with a lock per API, so reads are always consistent.
- **Performance monitor:** a `BackgroundService` that compares each API's recent average with its overall average.

## Project structure

```
TechTopicRadar.Api
  Clients          IExternalApiClient and one folder per external API
  Controllers      Auth, Aggregation, Statistics
  Infrastructure   Client registration, error handling, OpenAPI
  Models           Request and response types
  Services         Aggregation, caching, result shaping, tokens
  Statistics       Timing handler, statistics store, performance monitor
TechTopicRadar.Tests
```

## Limitations

- Cache, statistics and rate limits are in memory, so they are per instance and reset on restart.
- Each source returns at most 30 items per topic.
- Relevance uses substring matching, so "go" also matches "google".
- The demo user is configured in settings; a real system would use an identity provider.
