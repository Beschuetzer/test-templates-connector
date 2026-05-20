# Copilot Instructions — CSI Connector

## Scope

The architecture, ingestion, polling, mapper, and repository patterns documented below apply to the **Templates Connector** (`src/Trafera.Templates.Connector.ApiService/` and related projects).

## Repository Overview

This repository contains the **Templates Connector**, a .NET Aspire-orchestrated service that polls Infor CloudSuite Industrial (CSI/SyteLine) IDOs, normalizes the data into MongoDB, and exposes it via GraphQL and MassTransit events.

### Tech Stack

- .NET 10, C# 13, .NET Aspire 13.1
- MongoDB (data), RabbitMQ (MassTransit)
- HotChocolate GraphQL, MediatR, FluentValidation
- Trafera CodeBits shared libraries (referenced as project references from the `CodeBits` workspace folder)

### Key Projects

| Project | Purpose |
|---|---|
| `Trafera.Templates.Connector.AppHost` | Aspire orchestration — MongoDB, RabbitMQ, ApiService |
| `Trafera.Templates.Connector.ApiService` | Main service — ingestion, GraphQL, MassTransit consumers |
| `Trafera.Templates.Connector.ServiceDefaults` | Aspire service defaults (health, OTEL) |
| `Trafera.CSI.Shared` | Shared contracts — Models, Events/V1, Commands/V1 |

## C# Coding Standards

- Use C# 13 features. Target .NET 10.
- **Always use braces** `{}` for all control blocks, even single-line bodies.
- Use **file-scoped namespaces**: `namespace Trafera.Templates.Connector.ApiService.Ingestion.Customers;`
- Use **nullable reference types** (`<Nullable>enable</Nullable>` is on).
- Prefer `is null` / `is not null` over `== null` / `!= null`.
- Use `ConfigureAwait(false)` in all library/service `await` calls.
- All async methods accept `CancellationToken cancellationToken` as the last parameter.
- Use `nameof()` instead of string literals for member names.
- Do not emit "Arrange", "Act", "Assert" comments in tests.

## Architecture Patterns

### Four-Pipeline Architecture

The connector uses four distinct pipelines for data management:

#### 1. Sync Pipeline (Bulk Scheduled)
The primary data flow. `SyncHandlerBase` runs as periodic background jobs, discovering changed entities in CSI and bulk-processing them:

```
SyncHandlerBase (background job, adaptive chunking)
  → Query CSI for changed RecordDates in time window
  → Bisect window if chunk exceeds MaxItemsPerChunk
  → Batch hash lookup against raw_data collection
  → Skip unchanged entities (idempotent)
  → BulkUpsertRaw to raw_data collection
  → Map + BulkUpsert domain models
  → Publish MassTransit events for changed entities
```

Both Live and Historical sync modes use adaptive chunking (bisection algorithm).

#### 2. Ingest Pipeline (Single-Entity Recovery)
Handles individual entity re-ingestion for failure recovery:

```
IngestHandlerBase (MediatR handler, triggered by PollIngestionRecovery)
  → FetchRawAsync (call CSI API for single entity)
  → Compute SHA-256 canonical hash
  → Skip if hash unchanged (idempotent)
  → UpsertRaw to raw_data collection
  → ProcessRawAsync (map + upsert domain model)
  → Publish MassTransit event
```

#### 3. Remap Pipeline (Manual, MediatR)
Re-processes stored raw_data through an updated mapper without fetching from CSI:

```
RemapXxxHandler (MediatR handler, manual trigger)
  → GetStaleDocumentsAsync (find docs with outdated mapperVersion)
  → MapFromRaw through current mapper
  → BulkUpsertRaw (updates mapperVersion + hash)
  → BulkUpsert domain models
  → Loop until no stale docs remain
```

#### 4. Resync Pipeline (Manual, MediatR)
Resets sync state to force a full re-fetch from CSI on the next cycle:

```
ResyncXxxHandler (MediatR handler, manual trigger)
  → InvalidateHashesAsync (clear all hashes for entity type)
  → SetHistoricalEdgeAsync(DateTime.MinValue) (reset backfill state)
```

### Sync Modes

- `SyncMode.Live` — polls recent changes using `DefaultLookbackHours`, with adaptive chunking
- `SyncMode.Historical` — backfills from `HistoricalTargetDate` forward in `HistoricalChunkSizeHours` windows, with adaptive chunking

### CQRS Separation

- **Reads**: GraphQL queries are defined as `partial class Query` across entity-specific files in `Query/{Entity}/` subfolders. Each file resolves `IQueryable<T>` from read repository interfaces. Entity relationships are resolved via DataLoaders and type extensions. No MediatR involved.
- **Writes**: MassTransit consumers in `Commands/` dispatch to MediatR or directly process commands.

### Repository Pattern

Dual-interface pattern for each entity:

- `I{Entity}ReadRepository` (public) — `GetByIdAsync`, `GetByIdsAsync` (batch), `GetAll()` returning `IQueryable<T>` for GraphQL and DataLoaders
- `I{Entity}Repository` (internal, extends read) — adds `UpsertAsync`, `BulkUpsertAsync`
- `Mongo{Entity}Repository` (internal) — single implementation registered for both interfaces

Registration in `InfrastructureServiceExtensions.AddInfrastructure()`:
```csharp
services.AddScoped<MongoCustomerRepository>();
services.AddScoped<ICustomerRepository>(sp => sp.GetRequiredService<MongoCustomerRepository>());
services.AddScoped<ICustomerReadRepository>(sp => sp.GetRequiredService<MongoCustomerRepository>());
```

### Entity Type Constants

All entity type strings are defined in `Infrastructure/EntityTypes.cs` (e.g., `"SLCustomers"`, `"SLItems"`, `"SLCos"`). Always use these constants — never hardcode entity type strings.

## Naming Conventions

| Concept | Convention | Example |
|---|---|---|
| Domain model | `record` in `Trafera.CSI.Shared/Models/` | `Customer`, `Order`, `Item` |
| Events | `record` in `Trafera.CSI.Shared/Events/V1/` | `CustomerUpdated`, `OrderCreated` |
| Commands | `record` in `Trafera.CSI.Shared/Commands/V1/` | `SubmitOrderCommand` |
| Mapper | `internal static class` in `Ingestion/{Entity}/` | `CustomerMapper` with `Version`, `MappedProperties`, `MapFromRaw()` |
| Ingest command | `internal sealed record` implementing `IIngestCommand` | `IngestCustomer(string CustNum, bool PublishEvents, string Mode)` |
| Sync handler base | `internal abstract class` extending `SyncHandlerBase<TRequest, TOptions>` | `SyncCustomerHandlerBase<TRequest>` |
| Sync handlers | `internal sealed record` (command) + `internal sealed class` (handler) | `SyncCustomerChanges` / `SyncCustomerHistory` |
| Sync options | `internal sealed class` implementing `ISyncOptions` | `CustomerSyncOptions` with `SectionName` constant |
| Remap handler | `internal sealed record` + `internal sealed class` | `RemapCustomers` / `RemapCustomersHandler` |
| Resync handler | `internal sealed record` + `internal sealed class` | `ResyncCustomers` / `ResyncCustomersHandler` |
| MassTransit consumer | `internal sealed class` implementing `IConsumer<T>` | `UpdateCustomerConsumer` |
| Repository interface | `public interface` (read) / `internal interface` (write) | `ICustomerReadRepository` / `ICustomerRepository` |
| MongoDB repository | `internal sealed class` | `MongoCustomerRepository` |
| DataLoader (1:N) | `internal sealed class` extending `GroupedDataLoader` in `Query/{Entity}/` | `OrdersByCustNumDataLoader` |
| DataLoader (N:1) | `internal sealed class` extending `BatchDataLoader` in `Query/{Entity}/` | `CustomerByCustNumDataLoader` |
| Type extension | `internal sealed class` with `[ExtendObjectType]` in `Query/{Entity}/` | `CustomerTypeExtensions`, `OrderTypeExtensions` |

## Access Modifiers

- **public**: Domain models, events, commands (in `Trafera.CSI.Shared`), read repository interfaces, `Query` class
- **internal**: All implementation classes — mappers, ingest handlers, sync handlers, remap/resync handlers, write repositories, consumers, infrastructure services
- **private**: Class internals

## Key Abstractions

| Class | Location | Purpose |
|---|---|---|
| `IngestHandlerBase<T>` | `Trafera.Connector.Abstractions` (CodeBits) | Orchestrates fetch → hash → raw upsert → map → domain upsert → publish |
| `SyncHandlerBase<TReq, TOpts>` | `Trafera.Connector.Abstractions` (CodeBits) | Orchestrates Live/Historical sync cycles with adaptive chunking |
| `IIngestCommand` | `Trafera.Connector.Abstractions` (CodeBits) | Interface: `EntityId`, `PublishEvents`, `Mode` |
| `ISyncOptions` | `Trafera.Connector.Abstractions` (CodeBits) | Interface for sync configuration (intervals, batch sizes, historical target) |
| `CanonicalHasher` | `Trafera.Connector.Abstractions` (CodeBits) | Deterministic SHA-256 hashing of JSON for change detection |
| `IngestionMetrics` | `Trafera.Connector.Abstractions` (CodeBits) | OpenTelemetry metrics with parameterized meter name |
| `IngestionRecoveryFactory` | `Trafera.Connector.Abstractions` (CodeBits) | Registry mapping entity type → ingest command factory for retry logic |
| `IIngestionHealthTracker` | `Trafera.Connector.Abstractions` (CodeBits) | Tracks per-entity sync success/failure for health reporting |
| `IngestionEntityHealthCheck` | `Trafera.Connector.Abstractions` (CodeBits) | ASP.NET IHealthCheck — reports Degraded when sync failures exceed threshold |
| `IngestionHealthOptions` | `Trafera.Connector.Abstractions` (CodeBits) | Configurable thresholds: `ConsecutiveFailureThreshold`, `StaleDataThresholdMinutes` |
| `CsiSyncHelpers` | `Ingestion/CsiSyncHelpers.cs` | CSI-specific helpers: `ExtractPropertyValues`, `ChunkList` |

## Mappers

Mappers are **static classes** with hand-written mapping logic. Do not use AutoMapper, Mapster, or any mapping library.

- `Version` constant — increment when mapping logic changes (triggers re-processing of stale raw documents)
- `MappedProperties` constant — comma-separated IDO property names used in poll probe requests
- `MapFromRaw(JsonElement)` — pure function, no side effects, no async, throws `InvalidOperationException` for missing required fields

## Configuration

All sync/recovery config lives in `appsettings.json`:

- `CSI` — API credentials and base addresses (injected via Aspire parameters in AppHost)
- `CustomerSync` / `ItemSync` / `OrderSync` — per-entity sync intervals and batch sizes
- `IngestionRecovery` — max retries and retry interval
- `IngestionHealth` — consecutive failure threshold and stale data threshold for per-entity health checks
- `GraphQL` — service name, filtering/sorting/pagination settings

New entity types need a `{Entity}Sync` section and registration in `IngestionServiceExtensions.AddIngestion()`.

## Adding a New Entity Type

See `docs/connectors/adding-a-new-ido-type.md` for the full checklist. In summary, a new IDO type requires:

1. Domain model + events in `Trafera.CSI.Shared`
2. Entity type constant in `EntityTypes.cs`
3. Repository interfaces + MongoDB implementation + DI registration
4. Mapper, IngestHandler, SyncOptions, SyncHandlerBase, SyncChanges/SyncHistory handlers in `Ingestion/{Entity}/`
5. RemapXxx + ResyncXxx MediatR handlers in `Ingestion/{Entity}/`
6. Registration in `IngestionServiceExtensions` (options binding, recovery factory, health check, background jobs)
7. GraphQL queries as `partial class Query` in `Query/{Entity}/{Entity}Queries.cs`
8. DataLoaders and type extensions for entity relationships in `Query/{Entity}/`
9. Registration of type extensions in `QueryServiceExtensions.cs`
10. Configuration section in `appsettings.json`

## Anti-Corruption Layer

All CSI API interaction is encapsulated in the `Trafera.CSI` library (in the CodeBits workspace). The connector never calls CSI APIs directly — it sends MediatR queries defined in `Trafera.CSI/Requests/Queries/`. IDO definitions live in `Trafera.CSI/Schemas/Constants/IDOs.cs`.

## Testing

- Test framework: xUnit
- Assertions: FluentAssertions
- Mocking: NSubstitute
- HTTP mocking: MockHttpMessageHandler
- Tests directory: `tests/` (currently being built out)
- Follow Arrange-Act-Assert pattern without AAA comments
- Use descriptive test names: `MethodName_Scenario_ExpectedResult`