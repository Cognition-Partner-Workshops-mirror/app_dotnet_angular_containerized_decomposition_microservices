# Gap Analysis — Decomposed .NET Microservices

This document compares the current codebase against engineering best practices across seven categories. Each gap is rated by **Severity** (Critical / High / Medium / Low) and **Effort** to remediate (Small / Medium / Large).

---

## 1. Code Organization

### What's Good
- Clean Architecture layers per service (API → Domain → Infrastructure)
- Shared libraries (`Shared.Contracts`, `Shared.Infrastructure`) for cross-cutting concerns
- Database-per-service pattern correctly enforced
- Consistent project naming conventions

### Gaps

| # | Gap | Severity | Effort | Details |
|---|-----|----------|--------|---------|
| CO-1 | Four of five services are empty scaffolds | **Critical** | Large | Identity, Customer, Order, and Product services have no domain entities, no repository implementations, no business logic, and no EF Core entity configurations. Only Notification is functional. |
| CO-2 | Shared infrastructure not wired into services | **Medium** | Small | `CorrelationIdMiddleware` exists in `Shared.Infrastructure` but is not registered in any service's middleware pipeline. `Serilog.AspNetCore` is referenced but never configured. |
| CO-3 | `.sln` file missing `ProjectConfigurationPlatforms` | **Low** | Small | The solution file cannot be built with `dotnet build Microservices.sln` — individual `.csproj` files must be built separately. |
| CO-4 | No `docker-compose.override.yml` present | **Low** | Small | Referenced in README project structure but does not exist in the repo. |

---

## 2. Error Handling

### What's Good
- Notification controller returns proper HTTP status codes (`404 NotFound`, `201 Created`)

### Gaps

| # | Gap | Severity | Effort | Details |
|---|-----|----------|--------|---------|
| EH-1 | No global exception handling middleware | **High** | Small | No `UseExceptionHandler` or custom exception middleware. Unhandled exceptions will leak stack traces in Development and return generic 500s in Production. |
| EH-2 | No consistent error response format | **High** | Small | No `ProblemDetails` or standardized error envelope. Different services could return errors in different formats. |
| EH-3 | No try-catch in `OrderEventConsumer.HandleOrderPlaced` | **Medium** | Small | A rendering failure or DB exception will propagate unhandled up to the controller, returning a 500 with no structured error info. |
| EH-4 | No validation on `OrderPlacedEventDto` | **Medium** | Small | The POST endpoint accepts any payload without validating that `OrderId`, `CustomerId` are non-empty GUIDs or that `TotalAmount` is positive. |

---

## 3. Testing

### What's Good
- (None — no test infrastructure exists)

### Gaps

| # | Gap | Severity | Effort | Details |
|---|-----|----------|--------|---------|
| TS-1 | Zero test projects in the solution | **Critical** | Large | No unit tests, integration tests, or contract tests exist. The solution file has no test projects, and there are no `*.Tests.csproj` files. |
| TS-2 | No test infrastructure setup | **High** | Medium | No test frameworks (xUnit, NUnit), mocking libraries (Moq, NSubstitute), or test containers (Testcontainers) are referenced. |
| TS-3 | No contract tests for shared events | **Medium** | Medium | `OrderPlacedEvent` is a shared contract between Order and Notification services with no verification that both sides agree on the schema. |

---

## 4. Security

### What's Good
- Nullable reference types enabled across all projects
- Docker images use non-root `aspnet` base image

### Gaps

| # | Gap | Severity | Effort | Details |
|---|-----|----------|--------|---------|
| SE-1 | Database credentials hardcoded in plaintext | **Critical** | Small | `appsettings.json` files contain `Username=postgres;Password=postgres`. Docker Compose also hardcodes `POSTGRES_PASSWORD: postgres` and `RABBITMQ_DEFAULT_PASS: guest`. |
| SE-2 | No authentication or authorization | **Critical** | Large | Identity service is an empty scaffold. No JWT, OAuth, or API key authentication is configured on any endpoint. All APIs are publicly accessible. |
| SE-3 | No input validation | **High** | Small | No `[Required]`, `FluentValidation`, or model validation attributes on any DTO. The `OrderPlacedEventDto` accepts arbitrary values. |
| SE-4 | No HTTPS / TLS configuration | **Medium** | Small | All services listen on plain HTTP. No HTTPS redirection or certificate configuration. Acceptable for dev but needs attention for production. |
| SE-5 | No rate limiting on API Gateway | **Medium** | Small | YARP gateway has no rate limiting, throttling, or abuse prevention configured. |
| SE-6 | Hardcoded customer data in event consumer | **Low** | Small | `OrderEventConsumer` uses hardcoded `customer@example.com` and `Valued Customer` instead of resolving from Customer service. |

---

## 5. API Design

### What's Good
- RESTful conventions followed (resource-based routes, proper HTTP methods)
- Swagger/OpenAPI UI enabled in Development
- Pagination supported on Notification `GetAll` endpoint

### Gaps

| # | Gap | Severity | Effort | Details |
|---|-----|----------|--------|---------|
| AD-1 | No API versioning | **Medium** | Small | No URL segment, header, or query-string versioning strategy. Breaking changes would affect all consumers. |
| AD-2 | No pagination metadata | **Medium** | Small | Notification `GetAll` supports `page`/`pageSize` parameters but returns no total count, page count, or next/previous links. |
| AD-3 | No response DTOs / envelope | **Medium** | Small | Notification controller returns anonymous objects. No typed response DTOs for consistent serialization. |
| AD-4 | Scaffold endpoints return non-standard responses | **Low** | Small | Identity, Customer, Order, Product controllers return `{ service, status: "scaffold" }` which is not a meaningful API response. |
| AD-5 | Inconsistent route naming | **Low** | Small | Gateway routes use plural forms (`/api/customers/`) but controller routes use singular (`/api/customer`). Path prefix stripping may cause routing mismatches. |

---

## 6. Observability

### What's Good
- Health check endpoints (`/healthz`) on all services including the gateway
- Structured logging via `ILogger<T>` in Notification service
- Correlation ID middleware exists in shared infrastructure
- `Serilog.AspNetCore` package referenced

### Gaps

| # | Gap | Severity | Effort | Details |
|---|-----|----------|--------|---------|
| OB-1 | Serilog not configured in any service | **High** | Small | `Serilog.AspNetCore` is a dependency of `Shared.Infrastructure` but no service calls `UseSerilog()` or configures sinks. |
| OB-2 | Correlation ID middleware not registered | **High** | Small | `CorrelationIdMiddleware` exists but is not added to any service's middleware pipeline. |
| OB-3 | No metrics endpoint | **Medium** | Medium | No Prometheus, OpenTelemetry, or `dotnet-counters` metrics exposed. |
| OB-4 | No distributed tracing | **Medium** | Medium | No OpenTelemetry SDK, Jaeger, or Zipkin integration. Correlation IDs are the only tracing mechanism and they're not wired in. |
| OB-5 | Health checks are shallow | **Low** | Small | Health endpoints return a simple `Healthy` without checking database connectivity, RabbitMQ availability, or downstream service health. |
| OB-6 | No logging in scaffold services | **Low** | Small | Identity, Customer, Order, Product controllers inject `ILogger` but never use it beyond constructor injection. |

---

## 7. Resilience

### What's Good
- Docker Compose `depends_on` provides basic startup ordering

### Gaps

| # | Gap | Severity | Effort | Details |
|---|-----|----------|--------|---------|
| RE-1 | No retry policies or circuit breakers | **High** | Medium | No Polly, `Microsoft.Extensions.Http.Resilience`, or any retry/circuit breaker patterns. Database or downstream failures cause immediate errors. |
| RE-2 | No startup health check waits in Docker Compose | **High** | Small | Services depend on `postgres` and `rabbitmq` but without `condition: service_healthy`. Notification service may fail on startup if PostgreSQL isn't ready. |
| RE-3 | `EnsureCreated()` used instead of migrations | **Medium** | Medium | Notification service calls `db.Database.EnsureCreated()` at startup, which doesn't support schema evolution and can conflict with migrations. Other services don't even do this. |
| RE-4 | No timeout configuration | **Medium** | Small | No HTTP client timeouts, database command timeouts, or gateway timeout policies configured. |
| RE-5 | No graceful shutdown handling | **Low** | Small | No explicit `IHostApplicationLifetime` hooks or drain logic for in-flight requests. |
| RE-6 | No idempotency on event processing | **Medium** | Small | `OrderEventConsumer` creates a new notification for every call without checking for duplicate `OrderId` values. Reprocessing the same event creates duplicates. |

---

## Summary Table

| Category | Critical | High | Medium | Low | Total |
|----------|----------|------|--------|-----|-------|
| Code Organization | 1 | 0 | 1 | 2 | 4 |
| Error Handling | 0 | 2 | 2 | 0 | 4 |
| Testing | 1 | 1 | 1 | 0 | 3 |
| Security | 2 | 1 | 2 | 1 | 6 |
| API Design | 0 | 0 | 3 | 2 | 5 |
| Observability | 0 | 2 | 2 | 2 | 6 |
| Resilience | 0 | 2 | 3 | 1 | 6 |
| **Totals** | **4** | **8** | **14** | **8** | **34** |
