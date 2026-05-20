# Templates Connector

If you are starting here, read [scripts/README.md](scripts/README.md) first. It explains the repository initialization flow and should be the first step before doing anything else since it will rename all of the files in this repo.

This repository is the template for the Trafera connector stack: a .NET Aspire-based application host, an API service, shared contracts, service defaults, and tests. It is intentionally source-system agnostic so it can be reused for different connector implementations without carrying over product-specific terminology.

## Overview

The template is organized around a small set of consistent building blocks:

- `Trafera.Templates.Connector.AppHost` orchestrates the local and cloud-ready application graph.
- `Trafera.Templates.Connector.ApiService` contains the service composition root, ingestion pipeline, GraphQL API, and command handlers.
- `Trafera.Templates.Connector.ServiceDefaults` holds shared Aspire defaults.
- `Trafera.Templates.Shared` contains the shared contracts used by the connector.
- `tests/` contains the test project(s) for the API service.

## Repository Structure

```text
src/
├── Trafera.Templates.Connector.AppHost/      # Aspire orchestration host
│   ├── AppHost.cs                            # Application graph and environment wiring
│   └── infra/                                # Azure deployment templates generated from Aspire
├── Trafera.Templates.Connector.ApiService/   # Main connector service
│   ├── Program.cs                            # Composition root
│   ├── Commands/                             # MassTransit consumers
│   ├── Dashboard/                            # Razor dashboard pages
│   ├── Infrastructure/                      # Repositories, models, helpers
│   ├── Ingestion/                            # Entity-specific ingestion logic
│   └── Query/                                # GraphQL schema, resolvers, DataLoaders
├── Trafera.Templates.Connector.ServiceDefaults/ # Aspire service defaults
└── Trafera.Templates.Shared/                 # Shared models, commands, and events
tests/
└── Trafera.Templates.Connector.ApiService.Tests/
```

## First-Time Setup

1. Read [scripts/README.md](scripts/README.md).
2. Review the repository initialization script at [scripts/init.ps1](scripts/init.ps1).
3. Run the initialization script once the repository has been cloned and your GitHub CLI session is authenticated.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Podman](https://podman.io/) or [Docker Desktop](https://www.docker.com/products/docker-desktop/) for local containerized dependencies
- GitHub CLI (`gh`) for repository initialization

## Build and Run

```powershell
dotnet build src/Trafera.Templates.Connector.sln
```

```powershell
dotnet run --project src/Trafera.Templates.Connector.AppHost/Trafera.Templates.Connector.AppHost.csproj
```

The Aspire dashboard opens automatically when the AppHost is running.

## Deployment

For Azure deployment guidance, see [docs/deployment/README.md](docs/deployment/README.md). It explains how to initialize the Azure Developer CLI workflow, configure the pipeline, and handle the generated infrastructure files.

## Configuration

Runtime configuration is split between AppHost parameters and the ApiService `appsettings.json` file.

Common configuration areas include:

- source-system connection values supplied through Aspire parameters
- MongoDB connection and database names
- RabbitMQ connection and messaging settings
- GraphQL, ingestion, and observability options

## Linting

This repository uses CSharpier for C# formatting and lint-style checks. See [docs/linting/README.md](docs/linting/README.md) for the command to run locally and the exact tool that is configured for this repo.

## Related Documentation

- [scripts/README.md](scripts/README.md) — initialization and repository setup
- [docs/connectors/creating-a-new-connector.md](docs/connectors/creating-a-new-connector.md) — general connector guidance
- [docs/connectors/adding-a-new-ido-type.md](docs/connectors/adding-a-new-ido-type.md) — entity wiring patterns
