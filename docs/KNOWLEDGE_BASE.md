# Knowledge Base — Decomposed .NET Microservices

## 1. Architecture Overview

### System Context

This repository is the **target-state microservices scaffolding** produced by decomposing the monolithic QuickApp application. The monolith (hosted in `app_dotnet_angular_containerized_decomposition_monolith`) has been broken into five bounded-context services plus a YARP-based API gateway, all running on **.NET 10** and containerised with Docker.

### Service Topology

```
                          ┌────────────────┐
                          │   API Gateway  │
                          │  (YARP :5000)  │
                          └───────┬────────┘
              ┌───────┬───────┬───┴───┬───────────┐
              ▼       ▼       ▼       ▼           ▼
        ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────────┐
        │ Identity │ │ Customer │ │  Order   │ │ Product  │ │ Notification │
        │  :5001   │ │  :5002   │ │  :5003   │ │  :5004   │ │    :5005     │
        └────┬─────┘ └────┬─────┘ └────┬─────┘ └────┬─────┘ └──────┬───────┘
             │            │            │            │               │
             ▼            ▼            ▼            ▼               ▼
        ┌──────────────────────────────────────────────────────────────┐
        │                  PostgreSQL 16 (:5432)                       │
        │  identitydb │ customerdb │ orderdb │ productdb │ notificationdb │
        └──────────────────────────────────────────────────────────────┘
                                    │
                          ┌─────────┴─────────┐
                          │  RabbitMQ (:5672)  │
                          │  Mgmt UI (:15672)  │
                          └───────────────────┘
```

### Communication Patterns

| Pattern | Usage |
|---------|-------|
| **Synchronous HTTP/REST** | Client → API Gateway → downstream service |
| **Asynchronous Messaging (RabbitMQ)** | Order service → `OrderPlacedEvent` → Notification service (currently stubbed as an HTTP endpoint for local testing) |
| **Correlation ID Propagation** | `X-Correlation-ID` header via `CorrelationIdMiddleware` (shared infrastructure, not yet wired into service pipelines) |

### Infrastructure Components

| Component | Image / Version | Purpose |
|-----------|----------------|---------|
| PostgreSQL | `postgres:16-alpine` | Database-per-service persistence |
| RabbitMQ | `rabbitmq:3-management-alpine` | Async event bus between services |
| YARP Reverse Proxy | `Yarp.ReverseProxy 2.*` | API gateway, path-based routing |

---

## 2. Data Model Documentation

### Notification Service (fully implemented)

#### `OrderNotification` Entity

| Field | Type | Constraints | Description |
|-------|------|-------------|-------------|
| `Id` | `Guid` | PK | Unique notification identifier |
| `OrderId` | `Guid` | Indexed | Associated order |
| `CustomerId` | `Guid` | Indexed | Recipient customer |
| `OrderTotal` | `decimal(18,2)` | — | Order total in cents |
| `CustomerEmail` | `string` | MaxLength(256) | Recipient email |
| `CustomerName` | `string` | MaxLength(256) | Recipient display name |
| `Type` | `NotificationType` enum | — | `OrderConfirmation`, `OrderShipped`, `OrderDelivered`, `OrderCancelled` |
| `Status` | `NotificationStatus` enum | — | `Pending` → `Rendered` → `Sent` / `Failed` |
| `RenderedSubject` | `string?` | MaxLength(512) | Email subject after rendering |
| `RenderedBody` | `string?` | — | Full HTML body after rendering |
| `CreatedAt` | `DateTime` | — | Record creation timestamp |
| `SentAt` | `DateTime?` | — | Actual send timestamp |

### Other Services (Identity, Customer, Order, Product)

These services have **empty domain layers** (`.gitkeep` placeholder files in `Entities/` and `Interfaces/` directories). Their `DbContext` classes exist but contain no `DbSet` properties and no entity configurations — they are scaffolds awaiting migration from the monolith.

---

## 3. API Surface Map

### API Gateway (port 5000)

The YARP gateway routes requests by path prefix to downstream services:

| Route Pattern | Target Cluster | Downstream Address | Transform |
|---------------|---------------|-------------------|-----------|
| `/api/identity/{**catch-all}` | identity-cluster | `http://identity-service:5001/` | Strip `/api/identity` prefix |
| `/api/customers/{**catch-all}` | customer-cluster | `http://customer-service:5002/` | Strip `/api/customers` prefix |
| `/api/orders/{**catch-all}` | order-cluster | `http://order-service:5003/` | Strip `/api/orders` prefix |
| `/api/products/{**catch-all}` | product-cluster | `http://product-service:5004/` | Strip `/api/products` prefix |
| `/api/notifications/{**catch-all}` | notification-cluster | `http://notification-service:5005/` | Strip `/api/notifications` prefix |
| `/healthz` | — | Local | Health check |

### Identity Service (port 5001)

| Method | Endpoint | Request | Response | Status |
|--------|----------|---------|----------|--------|
| `GET` | `/api/identity` | — | `{ service, status }` | Scaffold |
| `GET` | `/api/identity/{id}` | `id: int` | `{ service, id }` | Scaffold |
| `GET` | `/healthz` | — | Health check | Implemented |
| `GET` | `/swagger` | — | OpenAPI UI | Dev only |

### Customer Service (port 5002)

| Method | Endpoint | Request | Response | Status |
|--------|----------|---------|----------|--------|
| `GET` | `/api/customer` | — | `{ service, status }` | Scaffold |
| `GET` | `/api/customer/{id}` | `id: int` | `{ service, id }` | Scaffold |
| `GET` | `/healthz` | — | Health check | Implemented |
| `GET` | `/swagger` | — | OpenAPI UI | Dev only |

### Order Service (port 5003)

| Method | Endpoint | Request | Response | Status |
|--------|----------|---------|----------|--------|
| `GET` | `/api/order` | — | `{ service, status }` | Scaffold |
| `GET` | `/api/order/{id}` | `id: int` | `{ service, id }` | Scaffold |
| `GET` | `/healthz` | — | Health check | Implemented |
| `GET` | `/swagger` | — | OpenAPI UI | Dev only |

### Product Service (port 5004)

| Method | Endpoint | Request | Response | Status |
|--------|----------|---------|----------|--------|
| `GET` | `/api/product` | — | `{ service, status }` | Scaffold |
| `GET` | `/api/product/{id}` | `id: int` | `{ service, id }` | Scaffold |
| `GET` | `/healthz` | — | Health check | Implemented |
| `GET` | `/swagger` | — | OpenAPI UI | Dev only |

### Notification Service (port 5005)

| Method | Endpoint | Request | Response | Status |
|--------|----------|---------|----------|--------|
| `GET` | `/api/notification` | `?page=1&pageSize=20` | Array of notification summaries | Implemented |
| `GET` | `/api/notification/{id:guid}` | `id: Guid` | Full notification detail | Implemented |
| `GET` | `/api/notification/{id:guid}/preview` | `id: Guid` | Rendered HTML email (`text/html`) | Implemented |
| `POST` | `/api/notification/events/order-placed` | `OrderPlacedEventDto { OrderId, CustomerId, TotalAmount, PlacedAt }` | `201 Created` with notification ID and preview URL | Implemented |
| `GET` | `/healthz` | — | Health check | Implemented |
| `GET` | `/swagger` | — | OpenAPI UI | Dev only |

---

## 4. Key Business Logic Inventory

### Notification Rendering Pipeline

1. **Event Ingestion**: `OrderEventConsumer.HandleOrderPlaced()` receives an `OrderPlacedEvent` (via HTTP endpoint or future RabbitMQ consumer).
2. **Notification Creation**: Creates an `OrderNotification` entity with status `Pending`, hardcoded customer info (`customer@example.com`, `Valued Customer`).
3. **Template Rendering**: `NotificationRenderer.RenderNotification()` dispatches by `NotificationType`:
   - `OrderConfirmation` → full styled HTML email with order summary card
   - All other types → minimal fallback HTML
4. **Currency Formatting**: `FormatCurrency()` divides by 100 (cents → dollars) and formats as `C2`.
5. **Persistence**: Rendered notification saved to PostgreSQL via `NotificationRepository`.
6. **Status Transitions**: `Pending` → `Rendered` (on successful render). `Sent` and `Failed` states exist but no send logic is implemented.

### Shared Contracts

- `OrderPlacedEvent(OrderId, CustomerId, TotalAmount, PlacedAt)` — integration event record for cross-service communication
- `ServiceHealthDto(ServiceName, Status, CheckedAt)` — standard health check DTO (not yet consumed by any service)

### Correlation ID Middleware

- `CorrelationIdMiddleware` generates or propagates `X-Correlation-ID` headers for distributed tracing
- **Not yet registered** in any service's middleware pipeline

---

## 5. Integration Points

| Integration | Technology | Configuration |
|-------------|-----------|---------------|
| **Database** | PostgreSQL 16 via Npgsql + EF Core | Connection string in `appsettings.json`, overridden by Docker Compose env vars |
| **Message Broker** | RabbitMQ 3 | Configured in `docker-compose.yml` (`guest/guest`); no application-level RabbitMQ client code exists yet |
| **API Gateway** | YARP 2.x | Route config in `ApiGateway/appsettings.json` |
| **Health Checks** | ASP.NET Core Health Checks | `/healthz` endpoint on all services |
| **OpenAPI** | Swashbuckle 7.x | Swagger UI available in Development environment on all services |
| **Logging** | Default ASP.NET Core logging | Serilog referenced in Shared.Infrastructure but not configured in service pipelines |

---

## 6. Build and Deployment Pipeline Summary

### Build

- **SDK**: .NET 10 (`global.json` pins to `10.0.100` with `latestFeature` roll-forward)
- **Solution**: `Microservices.sln` (missing `ProjectConfigurationPlatforms` — build individual `.csproj` files)
- **Build Command**: `cd src && for proj in $(find . -name "*.csproj" | sort); do dotnet build "$proj"; done`

### Containerization

- Each service has a multi-stage `Dockerfile` (SDK build → runtime publish)
- Base images: `mcr.microsoft.com/dotnet/sdk:10.0` (build) and `mcr.microsoft.com/dotnet/aspnet:10.0` (runtime)
- All Dockerfiles use `/p:UseAppHost=false` to produce framework-dependent deployments

### Docker Compose

- `docker-compose.yml` orchestrates all 5 services + API gateway + PostgreSQL + RabbitMQ
- Database-per-service pattern: each service connects to its own database (`identitydb`, `customerdb`, `orderdb`, `productdb`, `notificationdb`)
- No health check `depends_on` conditions — services may start before PostgreSQL is ready

### Kubernetes

- Helm charts are maintained in a separate repository: `app_dotnet_angular_containerized_decomposition_iac`
- Not included in this repo

### Test Suite

- No test projects exist in this repository
