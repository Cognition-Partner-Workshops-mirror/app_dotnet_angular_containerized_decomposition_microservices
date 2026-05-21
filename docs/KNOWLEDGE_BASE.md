# Knowledge Base — Decomposed .NET Microservices

> Generated from a full codebase audit of the **target-state** microservices repository
> decomposed from the QuickApp monolith.

---

## 1. Architecture Overview

### 1.1 System Context

This repository contains the **target scaffolding** for decomposing the monolithic QuickApp
application into cloud-native .NET 10 microservices. The monolith's bounded contexts have
been split into five independently deployable services fronted by a YARP-based API gateway.

| Layer | Technology |
|-------|-----------|
| Runtime | .NET 10 (ASP.NET Core) |
| ORM | Entity Framework Core 10 (Npgsql provider) |
| Database | PostgreSQL 16 (one logical DB per service) |
| API Gateway | YARP reverse-proxy |
| Messaging | RabbitMQ 3 (management plugin) |
| Containers | Docker, Docker Compose v3.8 |
| Orchestration | Kubernetes (Helm charts in separate repo) |
| API Docs | Swashbuckle / OpenAPI (Swagger UI, dev only) |
| Logging | Serilog (Shared.Infrastructure dependency) |
| Observability | Correlation-ID middleware (Shared.Infrastructure) |

### 1.2 Service Inventory

```
                        ┌──────────────────┐
                        │   API Gateway    │
                        │  (YARP :5000)    │
                        └───────┬──────────┘
          ┌─────────┬───────────┼───────────┬─────────────┐
          ▼         ▼           ▼           ▼             ▼
  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────────┐
  │ Identity │ │ Customer │ │  Order   │ │ Product  │ │ Notification │
  │  :5001   │ │  :5002   │ │  :5003   │ │  :5004   │ │    :5005     │
  └────┬─────┘ └────┬─────┘ └────┬─────┘ └────┬─────┘ └──────┬───────┘
       │            │            │            │               │
       └────────────┴────────────┴────────────┘               │
                         │                                    │
                    PostgreSQL :5432                    RabbitMQ :5672
```

| Service | Port | Bounded Context | Monolith Origin | Maturity |
|---------|------|-----------------|-----------------|----------|
| **API Gateway** | 5000 | Cross-cutting | New — replaces monolith entry point | Functional |
| **Identity** | 5001 | Auth & Users | `AuthorizationController`, `UserAccountController`, `UserRoleController` | Scaffold only |
| **Customer** | 5002 | Customer Profiles | `CustomerController`, customer models | Scaffold only |
| **Order** | 5003 | Order Management | `OrdersController`, order models | Scaffold only |
| **Product** | 5004 | Product Catalog | `ProductsController`, product models | Scaffold only |
| **Notification** | 5005 | Email & Alerts | `NotificationService`, notification models | **Implemented** |

### 1.3 Project Structure (per service)

Each service follows a **Clean Architecture** three-layer pattern:

```
<Service>/
├── <Service>.API/              # ASP.NET Core Web API (composition root)
│   ├── Controllers/            # HTTP controllers
│   ├── Services/               # Application-level services (Notification only)
│   ├── Program.cs              # Host bootstrap, DI wiring
│   ├── appsettings.json        # Service-specific config
│   ├── Dockerfile              # Multi-stage Docker build
│   └── <Service>.API.csproj
├── <Service>.Domain/           # Domain entities, enums, interfaces
│   └── <Service>.Domain.csproj
└── <Service>.Infrastructure/   # EF Core DbContext, repositories
    ├── Data/
    ├── Repositories/
    └── <Service>.Infrastructure.csproj
```

### 1.4 Shared Libraries

| Project | Purpose | Dependencies |
|---------|---------|-------------|
| **Shared.Contracts** | Cross-service DTOs and integration events | None |
| **Shared.Infrastructure** | Middleware (CorrelationId), health-check utilities, Serilog | `Shared.Contracts`, `Serilog.AspNetCore 8.*`, `Microsoft.Extensions.Diagnostics.HealthChecks 10.*` |

### 1.5 Communication Patterns

| Pattern | From → To | Mechanism | Status |
|---------|-----------|-----------|--------|
| Synchronous HTTP | Client → API Gateway → Service | YARP reverse-proxy with path-based routing | Implemented |
| Async Messaging | Order → Notification | RabbitMQ (`OrderPlacedEvent`) | Infrastructure declared; HTTP fallback implemented |
| Database-per-service | Each service → own PostgreSQL DB | EF Core + Npgsql | Implemented |

---

## 2. Data Models

### 2.1 Notification Service (fully modeled)

#### `OrderNotification` Entity

| Property | Type | Constraints | Description |
|----------|------|-------------|-------------|
| `Id` | `Guid` | PK | Unique notification identifier |
| `OrderId` | `Guid` | Indexed | Associated order reference |
| `CustomerId` | `Guid` | Indexed | Customer who placed the order |
| `OrderTotal` | `decimal` | `decimal(18,2)` | Order total (stored in cents) |
| `CustomerEmail` | `string` | MaxLength(256) | Recipient email address |
| `CustomerName` | `string` | MaxLength(256) | Recipient display name |
| `Type` | `NotificationType` | Enum | Notification category |
| `Status` | `NotificationStatus` | Enum | Lifecycle state |
| `RenderedSubject` | `string?` | MaxLength(512) | Email subject after rendering |
| `RenderedBody` | `string?` | — | Full HTML body after rendering |
| `CreatedAt` | `DateTime` | — | Creation timestamp (UTC) |
| `SentAt` | `DateTime?` | — | Send timestamp (null if unsent) |

#### Enums

| Enum | Values |
|------|--------|
| `NotificationType` | `OrderConfirmation`, `OrderShipped`, `OrderDelivered`, `OrderCancelled` |
| `NotificationStatus` | `Pending` → `Rendered` → `Sent` / `Failed` |

### 2.2 Shared Contracts

| Contract | Type | Fields | Publisher → Consumer |
|----------|------|--------|---------------------|
| `OrderPlacedEvent` | `record` | `OrderId (Guid)`, `CustomerId (Guid)`, `TotalAmount (decimal)`, `PlacedAt (DateTime)` | Order → Notification |
| `ServiceHealthDto` | `record` | `ServiceName (string)`, `Status (string)`, `CheckedAt (DateTime)` | Any service health endpoint |

### 2.3 Scaffold Services (Identity, Customer, Order, Product)

These services have **empty DbContexts** with `// TODO: Configure entity mappings migrated from monolith`.
No `DbSet<>` properties, no entity classes, and no domain models have been migrated yet.

---

## 3. API Surface Map

### 3.1 API Gateway Routes

All external traffic enters via the YARP gateway on port **5000**:

| Gateway Path | Target Cluster | Downstream URL | Transform |
|-------------|---------------|----------------|-----------|
| `/api/identity/{**catch-all}` | `identity-cluster` | `http://identity-service:5001/` | Strip `/api/identity` prefix |
| `/api/customers/{**catch-all}` | `customer-cluster` | `http://customer-service:5002/` | Strip `/api/customers` prefix |
| `/api/orders/{**catch-all}` | `order-cluster` | `http://order-service:5003/` | Strip `/api/orders` prefix |
| `/api/products/{**catch-all}` | `product-cluster` | `http://product-service:5004/` | Strip `/api/products` prefix |
| `/api/notifications/{**catch-all}` | `notification-cluster` | `http://notification-service:5005/` | Strip `/api/notifications` prefix |

### 3.2 Per-Service Endpoints

#### Identity Service (`:5001`) — Scaffold

| Method | Route | Description | Implementation |
|--------|-------|-------------|---------------|
| `GET` | `/api/identity` | List all identities | Stub — returns `{ service, status }` |
| `GET` | `/api/identity/{id}` | Get identity by ID | Stub — returns `{ service, id }` |
| `GET` | `/healthz` | Health check | ASP.NET built-in |

#### Customer Service (`:5002`) — Scaffold

| Method | Route | Description | Implementation |
|--------|-------|-------------|---------------|
| `GET` | `/api/customer` | List all customers | Stub — returns `{ service, status }` |
| `GET` | `/api/customer/{id}` | Get customer by ID | Stub — returns `{ service, id }` |
| `GET` | `/healthz` | Health check | ASP.NET built-in |

#### Order Service (`:5003`) — Scaffold

| Method | Route | Description | Implementation |
|--------|-------|-------------|---------------|
| `GET` | `/api/order` | List all orders | Stub — returns `{ service, status }` |
| `GET` | `/api/order/{id}` | Get order by ID | Stub — returns `{ service, id }` |
| `GET` | `/healthz` | Health check | ASP.NET built-in |

#### Product Service (`:5004`) — Scaffold

| Method | Route | Description | Implementation |
|--------|-------|-------------|---------------|
| `GET` | `/api/product` | List all products | Stub — returns `{ service, status }` |
| `GET` | `/api/product/{id}` | Get product by ID | Stub — returns `{ service, id }` |
| `GET` | `/healthz` | Health check | ASP.NET built-in |

#### Notification Service (`:5005`) — Implemented

| Method | Route | Description | Implementation |
|--------|-------|-------------|---------------|
| `GET` | `/api/notification` | List notifications (paginated: `?page=1&pageSize=20`) | Full — queries DB via repository |
| `GET` | `/api/notification/{id:guid}` | Get notification by ID | Full — returns detailed DTO |
| `GET` | `/api/notification/{id:guid}/preview` | HTML email preview | Full — returns `text/html` |
| `POST` | `/api/notification/events/order-placed` | Receive `OrderPlacedEvent` (HTTP fallback for RabbitMQ) | Full — creates, renders, persists |
| `GET` | `/healthz` | Health check | ASP.NET built-in |

---

## 4. Business Logic Inventory

### 4.1 Notification Service (implemented)

| Component | Responsibility | Key Logic |
|-----------|---------------|-----------|
| **OrderEventConsumer** | Processes `OrderPlacedEvent` messages | Creates `OrderNotification` entity, invokes renderer, persists via repository. Hardcodes customer info (`customer@example.com`, `"Valued Customer"`) as placeholder. |
| **NotificationRenderer** | Generates HTML email content | Uses C# raw string literals for template. Currency conversion: divides `TotalAmount` by 100 (cents → dollars). Pattern-matches on `NotificationType` to select template. |
| **NotificationRepository** | Data access for `OrderNotification` | Standard CRUD + pagination (`Skip/Take`). Ordered by `CreatedAt DESC`. |
| **NotificationController** | HTTP API surface | Pagination via query params. Dedicated preview endpoint for rendered HTML. HTTP fallback for event ingestion. |

### 4.2 Scaffold Services (Identity, Customer, Order, Product)

All four services have **identical stub implementations**:
- Two `GET` endpoints returning placeholder JSON
- Empty `DbContext` with no entity mappings
- No business logic, no repository interfaces, no domain entities

---

## 5. Integration Points

### 5.1 Database Connections

| Service | Database Name | Connection String Pattern |
|---------|--------------|--------------------------|
| Identity | `identitydb` | `Host=postgres;Database=identitydb;Username=postgres;Password=postgres` |
| Customer | `customerdb` | `Host=postgres;Database=customerdb;Username=postgres;Password=postgres` |
| Order | `orderdb` | `Host=postgres;Database=orderdb;Username=postgres;Password=postgres` |
| Product | `productdb` | `Host=postgres;Database=productdb;Username=postgres;Password=postgres` |
| Notification | `notificationdb` | `Host=postgres;Database=notificationdb;Username=postgres;Password=postgres` |

All services use the same PostgreSQL instance with separate logical databases.
Credentials are passed via environment variables in `docker-compose.yml`.

### 5.2 Message Broker

- **RabbitMQ 3** with management plugin (`:5672` AMQP, `:15672` management UI)
- Default credentials: `guest/guest`
- **Not yet wired** in application code — no RabbitMQ client library in any `.csproj`
- The Notification service uses an HTTP POST endpoint as a local-testing fallback

### 5.3 API Gateway (YARP)

- Path-based routing with prefix stripping
- No authentication, rate limiting, or circuit-breaker configuration
- All downstream targets use Docker Compose DNS names

### 5.4 Distributed Tracing

- `CorrelationIdMiddleware` in `Shared.Infrastructure` propagates `X-Correlation-ID` header
- **Not registered** in any service's `Program.cs` middleware pipeline

---

## 6. Build & Deployment Summary

### 6.1 Local Development

```bash
# All services via Docker Compose
cd src && docker compose up --build

# Individual service
cd src/Services/Identity/Identity.API && dotnet run
```

### 6.2 Docker Build Strategy

All services use identical **multi-stage Dockerfiles**:

1. **Base** — `mcr.microsoft.com/dotnet/aspnet:10.0` (runtime only)
2. **Build** — `mcr.microsoft.com/dotnet/sdk:10.0` (restore → build)
3. **Publish** — Release publish with `UseAppHost=false`
4. **Final** — Copy published output, set `ASPNETCORE_URLS`

### 6.3 Docker Compose Topology

| Service | Build Context | Port | Dependencies |
|---------|--------------|------|-------------|
| `api-gateway` | `./ApiGateway/Dockerfile` | 5000 | All 5 services |
| `identity-service` | `Services/Identity/Identity.API/Dockerfile` | 5001 | postgres, rabbitmq |
| `customer-service` | `Services/Customer/Customer.API/Dockerfile` | 5002 | postgres, rabbitmq |
| `order-service` | `Services/Order/Order.API/Dockerfile` | 5003 | postgres, rabbitmq |
| `product-service` | `Services/Product/Product.API/Dockerfile` | 5004 | postgres, rabbitmq |
| `notification-service` | `Services/Notification/Notification.API/Dockerfile` | 5005 | postgres, rabbitmq |
| `postgres` | `postgres:16-alpine` | 5432 | — |
| `rabbitmq` | `rabbitmq:3-management-alpine` | 5672, 15672 | — |

### 6.4 Kubernetes Deployment

- Helm charts maintained in the separate [`app_dotnet_angular_containerized_decomposition_iac`](https://github.com/Cognition-Partner-Workshops/app_dotnet_angular_containerized_decomposition_iac) repo
- Shared EKS cluster managed by [`platform-engineering-shared-services`](https://github.com/Cognition-Partner-Workshops/platform-engineering-shared-services)

### 6.5 SDK & Tooling

| Tool | Version |
|------|---------|
| .NET SDK | 10.0.100 (`global.json`, `rollForward: latestFeature`) |
| Docker base images | `mcr.microsoft.com/dotnet/aspnet:10.0`, `mcr.microsoft.com/dotnet/sdk:10.0` |
| PostgreSQL | 16 (Alpine) |
| RabbitMQ | 3 (management Alpine) |

### 6.6 NuGet Dependency Inventory

| Package | Version | Used By |
|---------|---------|---------|
| `Yarp.ReverseProxy` | 2.* | ApiGateway |
| `Microsoft.EntityFrameworkCore` | 10.* | All Infrastructure projects |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.* | All Infrastructure projects |
| `Microsoft.EntityFrameworkCore.Design` | 10.* | All API projects |
| `Swashbuckle.AspNetCore` | 7.* | All API projects |
| `Serilog.AspNetCore` | 8.* | Shared.Infrastructure |
| `Microsoft.Extensions.Diagnostics.HealthChecks` | 10.* | Shared.Infrastructure |
