# E-Commerce Backend — .NET Microservices

A small e-commerce backend split into independently deployable services: **Products**, **Orders**
and an **API Gateway**. Each service owns its own database and communicates asynchronously through
**RabbitMQ** integration events — no service ever reads another service's database.

<p>
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white">
  <img alt="ASP.NET Core" src="https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?logo=dotnet&logoColor=white">
  <img alt="RabbitMQ" src="https://img.shields.io/badge/RabbitMQ-3.13-FF6600?logo=rabbitmq&logoColor=white">
  <img alt="MassTransit" src="https://img.shields.io/badge/MassTransit-8.5-1a1a1a">
  <img alt="Ocelot" src="https://img.shields.io/badge/Ocelot-24-3C3C3D">
  <img alt="SQL Server" src="https://img.shields.io/badge/SQL%20Server-2022-CC2927?logo=microsoftsqlserver&logoColor=white">
  <img alt="Docker" src="https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white">
  <img alt="xUnit" src="https://img.shields.io/badge/tests-xUnit%202.9-5C2D91">
  <img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-green">
</p>

> All figures below (build, tests, endpoint behaviour, event propagation) were verified by building
> and running the full stack described in this document.

---

## Table of contents

- [Architecture](#architecture)
- [Services](#services)
- [Event flow](#event-flow)
- [Project structure](#project-structure)
- [Technologies](#technologies)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [API endpoints](#api-endpoints)
- [Tests](#tests)
- [Design decisions](#design-decisions)
- [Known limitations & future improvements](#known-limitations--future-improvements)

---

## Architecture

```mermaid
flowchart LR
    Client([Client])

    subgraph Gateway["ApiGateway :5047"]
        OC["Ocelot route table<br/>/apigateway/*"]
    end

    subgraph Products["ProductsAPI :5014"]
        PC["ProductsController"]
        PDB[("ProductsDb<br/>Product")]
    end

    subgraph Orders["OrdersAPI :5185"]
        ODC["OrdersController<br/>ProductsController (read model)"]
        CON["ProductCreatedConsumer"]
        ODB[("OrdersDb<br/>Orders + Products read model")]
    end

    MQ{{"RabbitMQ<br/>ProductCreated"}}

    Client -->|HTTP| OC
    OC -->|/apigateway/products| PC
    OC -->|/apigateway/orders| ODC
    PC --> PDB
    ODC --> ODB
    PC -.->|publish| MQ
    MQ -.->|consume| CON
    CON --> ODB

    classDef svc fill:#0f766e,color:#fff,stroke:#115e59
    classDef gw fill:#1d4ed8,color:#fff,stroke:#1e3a8a
    classDef bus fill:#ff6600,color:#fff,stroke:#cc5200
    class OC gw
    class PC,ODC,CON svc
    class MQ bus
```

## Services

| Service | HTTP | Database | Responsibility |
| --- | --- | --- | --- |
| **ProductsAPI** | `5014` (https `7285`) | `ProductsAPIContext` (SQL Server) | Owns the product catalogue; publishes `ProductCreated`. |
| **OrdersAPI** | `5185` (https `7031`) | `OrdersAPIContext` (SQL Server) | Owns orders; consumes `ProductCreated` into a local product read model. |
| **ApiGateway** | `5047` (https `7175`) | – | Single entry point; proxies `/apigateway/*` to the services (Ocelot). |
| **Contracts** | – | – | Shared integration-event contracts (one project, referenced by both services). |

Each service is an independent ASP.NET Core host with its own `Program.cs`, its own database and
its own configuration — services can be started, scaled or replaced separately.

## Event flow

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant GW as API Gateway
    participant P as ProductsAPI
    participant MQ as RabbitMQ
    participant O as OrdersAPI

    C->>GW: POST /apigateway/products
    GW->>P: POST /api/products
    P->>P: INSERT product (ProductsDb)
    P->>MQ: publish ProductCreated
    P-->>C: 201 Created
    MQ->>O: deliver ProductCreated
    O->>O: upsert product read model (OrdersDb)
    C->>GW: GET /apigateway/orders
    GW->>O: GET /api/orders
    O-->>C: 200 OK
```

MassTransit resolves the destination exchange from the **message type**, so both sides must
reference the same contract. The event is declared once in `Shared/Contracts` and consumed by
`OrdersAPI/Consumers/ProductCreatedConsumer.cs`, which is idempotent: replaying the same event
updates the existing row instead of inserting a duplicate.

## Project structure

```
MicroservicesApp/
├── ApiGateway/
│   ├── Program.cs                  # Ocelot + /health
│   ├── ocelot.json                 # route table
│   └── Dockerfile
├── ProductsAPI/
│   ├── Controllers/ProductsController.cs
│   ├── Data/ProductsAPIContext.cs
│   ├── Dtos/ProductDtos.cs
│   ├── Messaging/RabbitMqBusExtensions.cs
│   ├── Models/Product.cs
│   ├── Migrations/
│   ├── Program.cs
│   └── Dockerfile
├── OrdersAPI/
│   ├── Consumers/ProductCreatedConsumer.cs
│   ├── Controllers/{OrdersController,ProductsController}.cs
│   ├── Data/OrdersAPIContext.cs
│   ├── Dtos/OrderDtos.cs
│   ├── Messaging/RabbitMqBusExtensions.cs
│   ├── Models/{Order,Product}.cs
│   ├── Migrations/
│   ├── Program.cs
│   └── Dockerfile
├── Shared/Contracts/Events/ProductCreated.cs
├── tests/OrdersAPI.Tests/          # xUnit + EF Core InMemory + NSubstitute
├── docker-compose.yml
├── .env.example
└── MicroservicesApp.slnx
```

## Technologies

| Area | Choice |
| --- | --- |
| Runtime | .NET 10 (`net10.0`), ASP.NET Core Web API |
| Messaging | MassTransit **8.5** + RabbitMQ 3.13 (integration events) |
| API gateway | Ocelot 24 |
| Persistence | EF Core 10 + SQL Server, one database per service |
| API docs | Swagger / Swashbuckle (Swagger UI in Development) |
| Observability | `/health` per service, structured `ILogger` logging |
| Tests | xUnit, EF Core InMemory, NSubstitute |
| Orchestration | Docker Compose (SQL Server, RabbitMQ, three services) |

## Getting started

### Option A — Docker Compose (whole stack)

```bash
cp .env.example .env          # then set a strong MSSQL_SA_PASSWORD
docker compose up --build
```

| URL | Purpose |
| --- | --- |
| `http://localhost:5047/apigateway/products` | Products through the gateway |
| `http://localhost:5047/apigateway/orders` | Orders through the gateway |
| `http://localhost:5014/swagger` | Products API docs |
| `http://localhost:5185/swagger` | Orders API docs |
| `http://localhost:15672` | RabbitMQ management (guest / guest) |

### Option B — Local (LocalDB + local RabbitMQ)

Prerequisites: .NET 10 SDK, SQL Server LocalDB (or any SQL Server) and a RabbitMQ broker.

```bash
dotnet restore
dotnet build
dotnet test

# three terminals
dotnet run --project ProductsAPI      # http://localhost:5014
dotnet run --project OrdersAPI        # http://localhost:5185
dotnet run --project ApiGateway       # http://localhost:5047
```

In `Development` every service applies its own migrations on startup, so the databases are
created automatically.

Verify the whole flow in one go:

```bash
# 1. create a product through the gateway
curl -X POST http://localhost:5047/apigateway/products \
  -H "Content-Type: application/json" \
  -d '{"name":"USB-C Hub","stockQuantity":12,"price":45.50}'

# 2. the event is replicated asynchronously into the Orders read model
curl http://localhost:5185/api/products
```

## Configuration

Services read standard ASP.NET Core configuration; environment variables override JSON files:

| Setting | Default | Override |
| --- | --- | --- |
| `ConnectionStrings:ProductsAPIContext` | LocalDB `ProductsAPIContext` | `ConnectionStrings__ProductsAPIContext` |
| `ConnectionStrings:OrdersAPIContext` | LocalDB `OrdersAPIContext` | `ConnectionStrings__OrdersAPIContext` |
| `RabbitMq:Host` | `localhost` | `RabbitMq__Host` |
| `RabbitMq:Port` | `4001` | `RabbitMq__Port` |
| `RabbitMq:VirtualHost` | `/` | `RabbitMq__VirtualHost` |
| `RabbitMq:Username` / `Password` | `guest` / `guest` | `RabbitMq__Username`, `RabbitMq__Password` |
| `Database:MigrateOnStartup` | `true` (Development only) | `Database__MigrateOnStartup` |

> The default RabbitMQ port is **4001** because that is the mapping used by the development
> broker this project was built against. With the Docker Compose stack the port is **5672** and
> is injected by `docker-compose.yml`; change `RabbitMq:Port` in `appsettings.json` if your broker
> uses the standard port.
>
> **Credentials are never committed.** The `guest`/`guest` pair is the documented default of a
> local RabbitMQ container only — set `RabbitMq__Username`/`RabbitMq__Password` (or the values in
> `.env`) for anything else. For the SQL Server container, `MSSQL_SA_PASSWORD` comes from the
> untracked `.env` file.

Migrations (per service, the startup project selects the configuration):

```bash
dotnet ef migrations add <Name> --project ProductsAPI --startup-project ProductsAPI
dotnet ef database update --project ProductsAPI --startup-project ProductsAPI
```

## API endpoints

All routes are also reachable through the gateway by prefixing `/apigateway` to the path
(products → ProductsAPI, orders → OrdersAPI).

### ProductsAPI — `/api/products`

| Method | Route | Description | Success | Errors |
| --- | --- | --- | --- | --- |
| `GET` | `/api/products` | List products | `200` | – |
| `GET` | `/api/products/{productId}` | Get a product | `200` | `404` |
| `POST` | `/api/products` | Create a product (publishes `ProductCreated`) | `201` | `400` |
| `PUT` | `/api/products/{productId}` | Update a product | `204` | `400`, `404` |
| `DELETE` | `/api/products/{productId}` | Delete a product | `204` | `404` |

### OrdersAPI — `/api/orders` and `/api/products`

| Method | Route | Description | Success | Errors |
| --- | --- | --- | --- | --- |
| `GET` | `/api/orders` | List orders | `200` | – |
| `GET` | `/api/orders/{orderId}` | Get an order | `200` | `404` |
| `POST` | `/api/orders` | Create an order | `201` | `400` |
| `PUT` | `/api/orders/{orderId}` | Update an order | `204` | `400`, `404` |
| `DELETE` | `/api/orders/{orderId}` | Delete an order | `204` | `404` |
| `GET` | `/api/products` | Products replicated from `ProductCreated` events | `200` | – |

Every service exposes `GET /health`. The gateway serves its own `/health` before handing
requests to Ocelot.

`POST /api/orders` example:

```bash
curl -X POST http://localhost:5047/apigateway/orders \
  -H "Content-Type: application/json" \
  -d '{"customerName":"Ada Lovelace","productId":1}'
```

```json
{"orderId":5,"orderDate":"2025-01-15T08:24:02.0824985Z","customerName":"Ada Lovelace","productId":1}
```

## Tests

```bash
dotnet test
```

**7 xUnit tests** cover the event-driven part of the system and the orders API:

- `ProductCreatedConsumer` stores a new product in the read model.
- Replaying the same event is idempotent and updates the existing row.
- Distinct products produce distinct rows.
- `OrdersController` create/update/delete/get-by-id return the correct `ActionResult`s.

They run against the EF Core in-memory provider, so no broker or database is required.

## Design decisions

- **Database per service.** `ProductsDb` and `OrdersDb` are never joined across service boundaries;
  the Orders service keeps a local read model fed by events.
- **Asynchronous integration.** Products and Orders are decoupled at runtime: the Products service
  does not know who consumes its events, and a consumer outage does not break product creation.
- **One contract, shared.** The `ProductCreated` message lives in `Shared/Contracts` and is
  referenced by both services. Duplicating the class per service would make MassTransit publish to
  an exchange nobody listens to (the exchange name is derived from the message type).
- **Idempotent consumer.** The read model uses `ProductId` as its primary key, so re-delivery is safe.
- **Transport settings in configuration.** Host, port, virtual host and credentials come from
  `appsettings.json`/environment variables instead of being hard-coded in `Program.cs`.
- **Thin controllers, explicit DTOs.** Request payloads are validated DTOs, so clients cannot
  over-post fields such as identifiers.
- **Resilience.** SQL Server connections use EF Core's retry-on-failure strategy and consumers
  retry failing messages (`UseMessageRetry`) before they are dead-lettered.

### Note on the messaging library

The project was originally built against MassTransit 9.x. From version 9 the library requires a
commercial licence key at startup, so this repository targets **MassTransit 8.5.13** — the latest
freely licensed release — and runs without any additional configuration. Upgrade to 9.x if you
hold a licence and set `MT_LICENSE` accordingly.

## Known limitations & future improvements

- **Only `ProductCreated` is published.** Updates and deletions of a product are not propagated
  yet, so the Orders read model can drift; adding `ProductUpdated`/`ProductDeleted` events is the
  next step.
- **No transactional outbox.** A process crash between `SaveChanges` and `Publish` can lose an event;
  MassTransit's EF Core outbox would close that gap.
- **No authentication.** Add JWT bearer authentication at the gateway and validate it in services.
- **No centralised observability.** OpenTelemetry tracing across the gateway, services and broker
  would make event correlation visible end to end.
- **No saga.** Order creation does not yet validate stock through a distributed transaction.
- Integration tests against real containers (Testcontainers + SQL Server + RabbitMQ).

## License

Released under the [MIT License](LICENSE).
