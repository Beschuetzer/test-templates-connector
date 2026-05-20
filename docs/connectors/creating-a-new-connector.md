# Creating a New Connector

This guide explains how to build a connector for an external system other than CSI, using the same architectural patterns established by the CSI Connector. The goal is a .NET Aspire-orchestrated service that ingests data from a source system, normalizes it into MongoDB, and exposes it via GraphQL and MassTransit events.

## What is a Connector?

A Connector is a service that:

1. **Syncs** an external system for entity changes on a schedule
2. **Normalizes** raw source data into domain models
3. **Stores** both the raw data (for auditability) and mapped entities (for querying)
4. **Detects changes** via canonical hashing to avoid redundant processing
5. **Publishes events** when entities change, enabling downstream consumers to react
6. **Exposes a GraphQL API** for querying the normalized data
7. **Accepts commands** via MassTransit for on-demand operations (e.g., re-ingest, write-back)

The CSI Connector implements this for Infor CloudSuite Industrial. A new connector would do the same for a different source system (e.g., a different ERP, CRM, or SaaS API).

## Architecture Decisions

Before writing code, answer these questions:

| Decision | Options | CSI Connector Choice |
|---|---|---|
| **Source API type** | REST, SOAP, GraphQL, gRPC, file-based | REST (IDO Request Service) |
| **Change detection strategy** | Polling by timestamp, webhooks, change data capture | Sync by `RecordDate` |
| **Authentication** | OAuth 2.0, API key, basic auth, certificate | OAuth 2.0 client credentials |
| **Entity scope** | Which entities to ingest initially | Customers, Items, Orders |
| **Event contracts** | What events downstream consumers need | Created/Updated per entity type |
| **Write-back** | Does the connector need to push changes back to the source? | Planned (SubmitOrder stub exists) |

## High-Level Structure

A new connector follows this project layout, mirroring the CSI Connector:

```
src/
├── Trafera.{System}.Connector.AppHost/         # Aspire orchestration
│   └── Program.cs                               # Infrastructure + ApiService wiring
├── Trafera.{System}.Connector.ApiService/       # Main service
│   ├── Program.cs                               # Composition root
│   ├── Ingestion/                               # Sync and entity ingestion
│   │   └── {EntityName}/                        # One folder per entity type
│   ├── Infrastructure/                          # Repositories, entity types
│   ├── Commands/                                # MassTransit consumers
│   └── Query/                                   # GraphQL schema
├── Trafera.{System}.Connector.ServiceDefaults/  # Aspire service defaults
└── Trafera.{System}.Shared/                     # Shared contracts
    ├── Models/                                  # Domain models
    ├── Events/V1/                               # Event records
    └── Commands/V1/                             # Command records
```

## Component Checklist

### 1. Anti-Corruption Layer (ACL) Library

**Location**: CodeBits repository (e.g., `CodeBits/{SystemName}/`)

This library encapsulates all interaction with the external system's API. It should:

- Provide a typed HTTP client (or other transport client)
- Handle authentication and token management
- Define MediatR queries/commands for each API operation
- Map API-specific error handling into domain exceptions
- Expose configuration via an Options class

**Pattern to follow**: `Trafera.CSI` in CodeBits. Key components:

| CSI Library Component | Purpose | Your Equivalent |
|---|---|---|
| `CSIClient` / `ICSIClient` | HTTP client wrapper | Your API client |
| `CSIApiOptions` | Configuration (URL, credentials, timeout) | Your options class |
| `TokenAuthDelegatingHandler` | OAuth token injection | Your auth handler |
| `IDOs.cs` (constants) | Entity/endpoint definitions | Your resource definitions |
| `Requests/Queries/` | MediatR query implementations | Your API queries |
| `CSIExtensions.cs` | DI registration | Your DI extension |

The ACL library is a **standalone NuGet-packable library** with no dependency on the connector itself. Multiple services could consume it.

### 2. Shared Contracts Library

**Location**: Connector repository (e.g., `Trafera.{System}.Shared/`)

Contains the public contracts shared across services:

- **Models** — Immutable C# records with `Guid Id` (UUIDv7), a `required` primary key, and nullable properties
- **Events** — Minimal records with primary key + `DateTime Timestamp` in a `V1` namespace for versioning
- **Commands** — Records for write-back operations (e.g., `SubmitWidgetCommand`)

### 3. AppHost (Aspire Orchestration)

Define infrastructure resources and wire them to the API service:

```csharp
var builder = DistributedApplication.CreateBuilder(args);

var mongo = builder.AddMongoDB("mongo", ...).WithLifetime(ContainerLifetime.Persistent);
var mongodb = mongo.AddDatabase("{system}-connector-db");
var messaging = builder.AddRabbitMQ("RabbitMQ").WithLifetime(ContainerLifetime.Persistent);

// Source system credentials as parameters (secrets)
var apiKey = builder.AddParameter("{system}-api-key", secret: true);

builder.AddProject<Projects.Trafera_{System}_Connector_ApiService>("apiservice")
    .WithReference(mongodb).WithReference(messaging)
    .WaitFor(mongo).WaitFor(messaging)
    .WithEnvironment("{System}__ApiKey", apiKey)
    .WithHttpHealthCheck("/health");

builder.Build().Run();
```

### 4. ApiService Composition Root

`Program.cs` wires all layers together. Follow the CSI Connector pattern:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();                           // Aspire defaults (OTEL, health)
builder.AddMongoDBClient("{system}-connector-db", ...); // MongoDB client
builder.Services.AddInfrastructure();                   // Repositories
builder.Services.AddSingleton(TimeProvider.System);     // Testable time
builder.Services.Add{System}(builder.Configuration);    // ACL library
builder.Services.AddMediatRAndValidation(...);          // MediatR
builder.Services.AddBackgroundTasks(builder.Configuration);
builder.Services.AddIngestion(builder.Configuration);   // Polling + ingestion
builder.AddCommands();                                  // MassTransit consumers
builder.Services.AddQueryServices(builder.Configuration); // GraphQL

var app = builder.Build();
app.MapSyncTasks();                                // Register background tasks
app.MapTraferaGraphQL();
app.MapDefaultEndpoints();
app.Run();
```

### 5. Ingestion Abstractions

The shared `Trafera.Connector.Abstractions` library (in CodeBits at `Connector/src/Trafera.Connector.Abstractions/`) provides the reusable base classes and interfaces for any connector's ingestion pipeline:

| Component | Namespace | Purpose |
|---|---|---|
| `IIngestCommand` | `Ingestion` | Interface: `EntityId`, `PublishEvents`, `Mode` |
| `IngestHandlerBase<T>` | `Ingestion` | Fetch → hash → upsert raw → process → remove failure |
| `ISyncOptions` | `Ingestion` | Interface for sync configuration |
| `SyncHandlerBase<TReq, TOpts>` | `Ingestion` | Sync cycle orchestration (Live + Historical modes) with adaptive chunking |
| `SyncMode` | `Ingestion` | Enum: `Live`, `Historical` |
| `CanonicalHasher` | `Infrastructure` | Deterministic SHA-256 hashing of JSON documents |
| `IRawDataRepository` | `Infrastructure` | Stores raw JSON + hash + mapper version per entity |
| `IIngestionFailureRepository` | `Infrastructure` | Tracks retryable failures |
| `IngestionFailure` / `DeadLetter` | `Infrastructure` | Failure tracking models |
| `IngestionMetrics` | `Metrics` | Parameterized OpenTelemetry metrics (meter name via constructor) |
| `IngestionRecoveryFactory` | `Recovery` | Registry mapping entity type → ingest command factory for retry |
| `PollIngestionRecovery` | `Recovery` | MediatR command + handler for retrying failed ingestions |
| `IngestionRecoveryOptions` | `Recovery` | Configuration for retry intervals and max retries |
| `IIngestionHealthTracker` | `Health` | Tracks per-entity sync success/failure (singleton, thread-safe) |
| `IngestionEntityHealthCheck` | `Health` | ASP.NET `IHealthCheck` — reports Degraded when sync failures exceed threshold |
| `IngestionHealthOptions` | `Health` | Configurable thresholds: `ConsecutiveFailureThreshold`, `StaleDataThresholdMinutes` |

Add a project reference in your connector's `.csproj`:

```xml
<ProjectReference Include="..\..\..\CodeBits\Connector\src\Trafera.Connector.Abstractions\Trafera.Connector.Abstractions.csproj" />
```

Use the DI extension methods provided:

```csharp
services.AddIngestionMetrics("Trafera.{System}.Connector.Ingestion");
```

Register per-entity health checks using the provided extension method:

```csharp
services.Configure<IngestionHealthOptions>(configuration.GetSection(IngestionHealthOptions.SectionName));
services.AddHealthChecks()
    .AddIngestionEntityHealthCheck(EntityTypes.Widgets)
    .AddIngestionEntityHealthCheck(EntityTypes.Gadgets);
```

This gives each entity type an ASP.NET health check (e.g., `ingestion:SLWidgets`) that reports **Degraded** after consecutive sync failures exceed the configurable threshold. `SyncHandlerBase` automatically records success/failure to the health tracker — no per-connector code needed.

Note: `SyncHandlerBase` uses an abstract `ChunkExceedsLimitAsync` method instead of a `BuildProbeRequest` method. Each connector implements this to check whether a time window contains more records than the allowed limit, using whatever API call is appropriate for its source system.

### 6. Infrastructure Layer

With the shared library in place, your connector's infrastructure layer only needs:

| Component | Purpose |
|---|---|
| `EntityTypes.cs` | String constants for entity type keys |
| `MongoRawDataRepository` | MongoDB implementation of `IRawDataRepository` |
| `MongoIngestionFailureRepository` | MongoDB implementation of `IIngestionFailureRepository` |
| `MongoIndexInitializer` | Creates MongoDB indexes on startup |
| `InfrastructureServiceExtensions.cs` | DI registration for all repositories |

The `CanonicalHasher`, repository interfaces, failure models, and metrics all come from `Trafera.Connector.Abstractions`. The raw data repository and ingestion failure repository are **entity-type-agnostic** — you provide concrete MongoDB implementations.

### 7. Entity-Specific Ingestion

For each entity type, follow the same file-per-concern pattern documented in [Adding a New IDO Type](adding-a-new-ido-type.md):

- Mapper (static, pure, versioned)
- Ingest command + handler (extends `IngestHandlerBase`)
- Sync options (implements `ISyncOptions`)
- Sync handler base (extends `SyncHandlerBase`)
- Sync Changes handler (`SyncMode.Live`)
- Sync History handler (`SyncMode.Historical`)
- Remap handler (re-maps stale raw data through updated mapper)
- Resync handler (resets sync state for full re-fetch)
- Repository interfaces (read + write)
- MongoDB repository implementation

The key difference from the CSI Connector is what happens in `FetchRawAsync` — instead of sending a MediatR query to the `Trafera.CSI` library, you send a query to your ACL library.

### 8. Query Layer (GraphQL)

Identical pattern:

- A `Query.cs` root type with `[UsePaging]`, `[UseFiltering]`, `[UseSorting]` attributes
- Read repository interfaces injected via `[Service]`
- `IQueryable<T>` returned for list queries (HotChocolate handles pagination)
- Single-entity lookups by primary key

### 9. Command Layer (MassTransit)

- Define command records in the Shared library (`Commands/V1/`)
- Create `IConsumer<T>` implementations in the `Commands/` folder
- Register via `AddMassTransit` with assembly scanning

## Trafera CodeBits Libraries to Reuse

These libraries from the CodeBits repository provide the shared infrastructure:

| Library | Purpose |
|---|---|
| `Trafera.Connector.Abstractions` | Ingestion base classes, interfaces, metrics, recovery, canonical hashing |
| `Trafera.MediatR` | MediatR registration with FluentValidation pipeline |
| `Trafera.MassTransit` | MassTransit + RabbitMQ registration helpers |
| `Trafera.BackgroundTasks` | Periodic background job scheduling (`IPeriodicBackgroundWorkerService`) |
| `Trafera.GraphQL` | HotChocolate GraphQL setup with filtering/sorting/pagination |
| `Trafera.MongoDB` | MongoDB conventions, index creation utilities |
| `Trafera.Observability` | OpenTelemetry configuration |
| `Trafera.Standards` | Shared coding standards and conventions |
| `Trafera.Aspire.ServiceDefaults` | Aspire service default configuration |

Reference these as project references during development. They are published as NuGet packages for production builds.

## Configuration & Secrets

Follow the Aspire parameters pattern for credentials:

1. Define parameters in the AppHost with `secret: true` annotation
2. Inject via `WithEnvironment("{Section}__{Key}", parameter)`
3. Bind to an Options class via `IConfiguration.GetSection()`
4. Use .NET user secrets for local development on the AppHost project

## What Not to Do

- **Don't couple to another connector** — Each connector is an independent service. They share patterns, not code (except CodeBits libraries).
- **Don't skip the ACL library** — Wrapping the external API in a dedicated library prevents source-system concerns from leaking into the connector.
- **Don't hardcode credentials** — All secrets flow through Aspire parameters or environment variables.
- **Don't skip change detection** — The canonical hash comparison prevents redundant processing and event spam. Always implement it.
- **Don't skip raw data storage** — Storing the original JSON alongside the mapped entity enables re-processing when mapper logic changes (bump the mapper `Version`).

## Further Reading

- [Adding a New IDO Type](adding-a-new-ido-type.md) — Detailed checklist for entity-level implementation (applicable to any connector, not just CSI)
