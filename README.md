# DevIntel MCP

DevIntel MCP is a Model Context Protocol (MCP) server that gives MCP clients access to global development and economic data from the World Bank World Development Indicators (WDI) API.

The server exposes country discovery, indicator discovery and metadata, and historical indicator observations through read-only MCP tools. It is designed to help an AI assistant find valid World Bank identifiers, retrieve data for a bounded set of countries and years, and understand data completeness without treating missing values as zero.

## Features

- Country and economy discovery by name or country code.
- Economic indicator search by code or name.
- Indicator metadata, including definition, unit, and source information.
- Historical annual observations for one indicator and up to 20 countries.
- Deterministic growth analysis with absolute change, percentage growth, CAGR, and year-over-year growth.
- Completeness status and explicit missing-observation information.
- HTTP MCP transport at `/mcp`.
- Hybrid caching for catalogs, metadata, observations, and negative lookups.
- Resilient World Bank HTTP access with retries, timeouts, jitter, and a circuit breaker.
- OpenTelemetry traces, metrics, and logs exported to an OTLP collector.
- Startup validation for provider and caching configuration.

## Requirements

- .NET 10 SDK.
- Network access to `https://api.worldbank.org/v2/` when data is not available in the cache.
- An MCP-compatible client that supports HTTP transport.

## Run locally

From the repository root:

```bash
dotnet run --project src/DevIntel.Mcp.Server
```

The server listens on the URL reported by ASP.NET Core. The MCP endpoint is:

```text
http://localhost:5000/mcp
```

The actual port can vary by local launch settings. The root endpoint returns a small service description and confirms the configured endpoint:

```bash
curl http://localhost:5000/
```

Build the complete solution with:

```bash
dotnet build DevIntel.Mcp.sln
```

Run the test suite with:

```bash
dotnet test DevIntel.Mcp.sln
```

## MCP tools

All tools are read-only and are discovered from the server assembly.

### `get_countries`

Returns available countries and economies. An optional `search` value matches the country name, World Bank code, or ISO two-letter code. Results are ordered by name.

- `search`: optional search text.
- `limit`: result count from `1` to `300`; default `50`.

Use this tool first when a client needs to translate a human-readable country into a valid World Bank code.

### `get_country`

Returns one country or economy by its two-letter or three-letter code, for example `NG`, `NGA`, `USA`, or `GBR`.

### `search_indicators`

Searches indicator names and codes and returns ranked matches.

- `query`: required search text such as `GDP`, `inflation`, or `population`.
- `limit`: result count from `1` to `100`; default `20`.

Exact code and name matches are ranked ahead of prefix and general text matches. Use the resulting indicator code in the observation and metadata tools.

### `get_indicator_metadata`

Returns the definition, measurement unit, and source information for a World Bank indicator. For example, `NY.GDP.MKTP.CD` is the indicator code for GDP in current US dollars.

### `get_indicator_observations`

Returns annual observations for one indicator over an inclusive year range and one or more countries.

- `countryCodes`: one to twenty two-letter or three-letter country codes.
- `indicatorCode`: a World Bank indicator code.
- `startYear`: first year, inclusive.
- `endYear`: last year, inclusive.

The application validates that years are between `1900` and `2100`, that the start year is not after the end year, and that the request contains no more than `500` expected country-year observations. Results include availability/completeness information and missing observations. Missing observations are not zero and must not be invented or extrapolated by a client.

A typical discovery flow is:

1. Call `get_countries` or `get_country` to resolve country codes.
2. Call `search_indicators` to find the required indicator code.
3. Call `get_indicator_metadata` to understand the indicator before interpreting values.
4. Call `get_indicator_observations` for the required countries and year range.

### `calculate_indicator_growth`

Calculates growth for a supported World Bank indicator over at least two years.

- `countryCodes`: one to twenty two-letter or three-letter country codes.
- `indicatorCode`: a supported World Bank indicator code.
- `startYear`: first year, inclusive.
- `endYear`: last year, inclusive and later than `startYear`.

The result includes each country's absolute change, total percentage growth, compound annual growth rate (CAGR), year-over-year values, completeness status, and methodology limitations. Missing observations are excluded rather than replaced with zero.

Supported indicator codes are:

- `NY.GDP.MKTP.CD` — GDP in current US dollars
- `NY.GDP.MKTP.KD` — GDP in constant local currency units
- `NY.GDP.PCAP.CD` — GDP per capita in current US dollars
- `NY.GDP.PCAP.KD` — GDP per capita in constant local currency units
- `SP.POP.TOTL` — total population
- `NE.EXP.GNFS.CD` — exports of goods and services in current US dollars
- `NE.IMP.GNFS.CD` — imports of goods and services in current US dollars

For real economic growth, prefer constant-price indicators such as `NY.GDP.MKTP.KD`. Nominal GDP and trade indicators do not remove the effects of inflation or exchange-rate changes.

## Configuration

Configuration is read from `src/DevIntel.Mcp.Server/appsettings.json` and can be overridden using the normal ASP.NET Core configuration providers, such as `appsettings.Development.json` or environment variables.

### World Bank provider

The `WorldBank` section controls the upstream API:

```json
{
  "WorldBank": {
    "BaseUrl": "https://api.worldbank.org/v2/",
    "PageSize": 500,
    "MaxPages": 100,
    "SourceId": 2
  }
}
```

- `BaseUrl`: must be an absolute HTTPS URL ending in `/`.
- `PageSize`: upstream page size from `1` to `1000`; default `500`.
- `MaxPages`: maximum number of pages fetched for a provider operation; default `100` and maximum `1000`.
- `SourceId`: positive source identifier used by the provider; default `2`.

The HTTP client uses a `45`-second total request timeout, a `10`-second attempt timeout, up to three retry attempts with one-second jittered delays, and a circuit breaker that opens after sustained failures.

### Caching

The `Caching` section configures the hybrid cache:

```json
{
  "Caching": {
    "Enabled": true,
    "KeyPrefix": "devintel:v1:worldbank:wdi",
    "CountryCatalogExpiration": "1.00:00:00",
    "IndicatorCatalogExpiration": "1.00:00:00",
    "MetadataExpiration": "1.00:00:00",
    "ObservationExpiration": "06:00:00",
    "NegativeExpiration": "00:05:00",
    "LocalCacheExpiration": "00:15:00",
    "MaximumPayloadBytes": 16777216,
    "MaximumKeyLength": 512
  }
}
```

Defaults are:

| Setting | Default | Purpose |
| --- | ---: | --- |
| `Enabled` | `true` | Enables the configured cache policy. |
| `CountryCatalogExpiration` | 24 hours | Lifetime of the country catalog. |
| `IndicatorCatalogExpiration` | 24 hours | Lifetime of the indicator catalog. |
| `MetadataExpiration` | 24 hours | Lifetime of indicator metadata. |
| `ObservationExpiration` | 6 hours | Lifetime of observation responses. |
| `NegativeExpiration` | 5 minutes | Lifetime of negative/not-found results. |
| `LocalCacheExpiration` | 15 minutes | Local cache lifetime within the hybrid cache. |
| `MaximumPayloadBytes` | 16 MiB | Maximum cached payload size. |
| `MaximumKeyLength` | 512 | Maximum cache key length. |

All expiration values, the key prefix, payload limit, and key limit are validated at startup. `Enabled` is available for policy configuration; the cache decorator is registered as part of the infrastructure composition.

## Observability

The server exports OpenTelemetry:

- traces for MCP tool execution, ASP.NET Core requests, HTTP clients, and cache operations;
- metrics for MCP/cache activity, ASP.NET Core, HTTP clients, and the .NET runtime;
- logs with scopes, formatted messages, and parsed state values.

The `http` launch profile sends OTLP data to `http://localhost:4317` using gRPC. Override the collector by setting standard OpenTelemetry environment variables, for example:

```bash
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317 \
OTEL_EXPORTER_OTLP_PROTOCOL=grpc \
dotnet run --project src/DevIntel.Mcp.Server
```

The OTLP export settings do not prevent the MCP server from starting when no collector is running.

## Architecture

The solution is organized as a small layered application:

```text
MCP client
    |
    | HTTP MCP transport: /mcp
    v
DevIntel.Mcp.Server
    |  MCP tools, input descriptions, result/error mapping
    v
DevIntel.Application
    |  use cases, domain models, validation, completeness rules
    v
IDevelopmentDataProvider
    |
    +--> DevIntel.Infrastructure
    |       hybrid-cache decorator and cache policies
    |
    +--> DevIntel.Providers.WorldBank
            World Bank API client, DTOs, paging, resilience
                    |
                    v
            https://api.worldbank.org/v2/

DevIntel.Analytics
    |  growth calculations and indicator analysis policy
    v
calculate_indicator_growth MCP tool
```

### `DevIntel.Mcp.Server`

This is the executable host and MCP adapter. `Program.cs` creates the ASP.NET Core application, registers the application, World Bank, and infrastructure services, enables the HTTP MCP transport, and discovers tool classes from the assembly. `CountryTools` and `IndicatorTools` define the public MCP contract and convert application/provider failures into safe MCP tool results.

### `DevIntel.Application`

This layer contains provider abstractions, application models, and use-case logic. `IndicatorObservationService` validates requests, resolves country codes and indicator metadata, enforces the maximum request size, and calculates the result status and completeness from the returned series. Because it depends on `IDevelopmentDataProvider`, the application layer does not depend directly on the World Bank API.

### `DevIntel.Analytics`

This layer calculates country growth from observations while keeping missing data out of the calculations. It computes absolute change, total percentage growth, CAGR, and year-over-year growth, and it exposes indicator-specific limitations through `IndicatorAnalysisPolicy`.

### `DevIntel.Providers.WorldBank`

This adapter implements `IDevelopmentDataProvider` using a typed `HttpClient`. It translates World Bank JSON contracts and paged responses into application-facing models. Provider options are validated at startup, and the HTTP pipeline adds retry, timeout, and circuit-breaker resilience.

### `DevIntel.Infrastructure`

Infrastructure adds cross-cutting runtime behavior without changing the application contract. It binds and validates `CachingOptions`, configures `HybridCache`, creates cache policies, and decorates the provider with `CachedDevelopmentDataProvider`. This keeps cache concerns outside both the use-case layer and the upstream API adapter.

### Dependency direction

The application layer owns the `IDevelopmentDataProvider` abstraction. The World Bank provider implements it, and infrastructure decorates it. The server composes the implementations at startup:

```text
WorldBankApiClient -> IDevelopmentDataProvider
CachedDevelopmentDataProvider -> IDevelopmentDataProvider
IndicatorObservationService -> IDevelopmentDataProvider
IndicatorAnalyticsService -> IIndicatorObservationService
MCP tools -> application, analytics, and infrastructure services
```

This arrangement makes the application logic testable with a fake provider and allows another data source to be added by implementing the same abstraction and registering it in the composition root.

## Project layout

```text
src/
  DevIntel.Application/          Use cases, abstractions, models, validation
  DevIntel.Analytics/           Growth calculations and analysis policy
  DevIntel.Infrastructure/      Caching and cross-cutting infrastructure
  DevIntel.Mcp.Server/           ASP.NET Core host and MCP tools
  DevIntel.Providers.WorldBank/ World Bank API adapter and contracts
sandbox/
  DevIntel.Sandbox/              Local experimentation project
test/
  DevIntel.Analytics.Tests/
                                  Growth calculator tests
  DevIntel.Providers.WorldBank.Tests/
                                  Provider tests and HTTP test doubles
```

## Development notes

- Use `search_indicators` before requesting observations when an indicator code is unknown.
- Treat `MissingObservation` entries as unavailable data, not zero values.
- Keep provider-specific DTOs in `DevIntel.Providers.WorldBank`; expose application models across the abstraction boundary.
- Add a provider implementation and dependency-injection registration to support another data source without changing the MCP tool contract.
- Keep cache durations and payload/key limits in configuration rather than hard-coding environment-specific values.

## License

No license has been specified in this repository yet.