# Federated GraphQL Gateway

## Overview

The connector architecture uses a **Federated GraphQL** approach where each connector (CSI, CHO, etc.) is an independent subgraph with its own schema, models, and data store. A future **HotChocolate Fusion gateway** will compose these subgraphs into a unified API for consumers.

## Architecture

```
┌─────────────────────────────────────────────────────┐
│                  GraphQL Gateway                     │
│              (HotChocolate Fusion)                   │
│                                                     │
│  Unified schema — single endpoint for all consumers  │
└───────────┬─────────────────────────┬───────────────┘
            │                         │
            ▼                         ▼
┌───────────────────┐     ┌───────────────────┐
│   CSI Connector    │     │   CHO Connector    │
│   (subgraph)       │     │   (subgraph)       │
│                    │     │                    │
│  Customers         │     │  Customers         │
│  Items             │     │  Items             │
│  Orders            │     │  Quotes            │
│                    │     │  Orders            │
│  Key: CustNum      │     │  Key: CustomerNumber│
└────────┬──────────┘     └────────┬──────────┘
         │                         │
         ▼                         ▼
    MongoDB (CSI)             MongoDB (CHO)
```

## Design Decisions

### Why Federated (not Shared Models)?

| Concern | Federated | Shared Canonical Models |
|---|---|---|
| Coupling | Each connector is fully independent | Shared model library creates coupling |
| Deployment | Deploy connectors independently | Model changes require coordinated deploys |
| Schema evolution | Each subgraph evolves its own schema | Must negotiate schema changes across teams |
| Data ownership | Clear — each connector owns its data | Ambiguous — who owns the canonical model? |
| Complexity | Gateway adds a layer | Simpler initially, harder to scale |

### Shared Key: CustomerNumber

Both CSI and CHO track customers. The gateway will correlate them by a shared business key:

- **CSI** uses `CustNum` (e.g., `"12345"`)
- **CHO** uses `CustomerNumber` (e.g., `"CUST12345"`)

The gateway maps these via a `@key` directive or Fusion entity resolution. The exact mapping depends on how customer numbers are synchronized between the two ERP systems.

## Subgraph Responsibilities

### CSI Connector Subgraph

- **Entities**: Customers, Items, Orders
- **Source**: Infor CloudSuite Industrial (SyteLine) IDOs
- **Change detection**: RecordDate-based time windows with adaptive chunking
- **GraphQL endpoint**: `/graphql` on CSI Connector ApiService

### CHO Connector Subgraph

- **Entities**: Customers, Items (derived from order lines), Quotes, Orders
- **Source**: ChannelOnline XML API via export requests
- **Change detection**: ModifiedSince-based export queries
- **GraphQL endpoint**: `/graphql` on CHO Connector ApiService

## Gateway Implementation Plan

### Phase 1: Independent Subgraphs (Current)

Each connector runs as a standalone GraphQL server. Consumers query each connector directly.

### Phase 2: HotChocolate Fusion Gateway

1. **Create a gateway project** (`Trafera.Connector.Gateway`) using HotChocolate Fusion
2. **Register subgraphs** — point to each connector's `/graphql` endpoint
3. **Define entity resolution** — map shared keys (`CustomerNumber`) across subgraphs
4. **Deploy gateway** — single endpoint for consumers

### Phase 3: Cross-Connector Queries

With the gateway in place, consumers can query across connectors:

```graphql
query {
  # Query CHO customers with their CSI orders
  choCustomers(where: { customerNumber: { eq: "CUST12345" } }) {
    customerNumber
    name
    choOrders {
      orderNumber
      totalAmount
    }
    # Resolved from CSI subgraph via shared key
    csiCustomer {
      custNum
      csiOrders {
        coNum
        amount
      }
    }
  }
}
```

## Adding a New Connector Subgraph

1. Follow the [Creating a New Connector](creating-a-new-connector.md) guide
2. Ensure the connector exposes a `/graphql` endpoint with HotChocolate
3. Identify shared entity keys (e.g., CustomerNumber) for cross-subgraph resolution
4. Register the new subgraph in the gateway configuration
5. Define entity resolution rules for shared entities

## Configuration

Each subgraph is configured independently via its own `appsettings.json`. The gateway will have its own configuration pointing to subgraph endpoints:

```json
{
  "Gateway": {
    "Subgraphs": {
      "CSI": {
        "Endpoint": "https://csi-connector/graphql"
      },
      "CHO": {
        "Endpoint": "https://cho-connector/graphql"
      }
    }
  }
}
```

## References

- [HotChocolate Fusion Documentation](https://chillicream.com/docs/hotchocolate/distributed-schema/fusion)
- [Adding a New IDO Type](adding-a-new-ido-type.md) (CSI-specific)
- [Creating a New Connector](creating-a-new-connector.md)
