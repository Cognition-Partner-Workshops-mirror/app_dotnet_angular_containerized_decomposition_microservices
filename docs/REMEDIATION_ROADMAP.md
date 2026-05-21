# Remediation Roadmap — Decomposed .NET Microservices

Gaps from the [Gap Analysis](./GAP_ANALYSIS.md) are prioritized into three phases based on severity and effort. Each item includes a **Devin prompt** that can be executed directly to implement the fix.

---

## Phase 1 — Quick Wins (High Severity / Low Effort)

These items address critical or high-severity gaps that can be resolved with small, focused changes.

### 1.1 Add Global Exception Handling Middleware (EH-1, EH-2)

**Gaps**: EH-1, EH-2 | **Severity**: High | **Effort**: Small

> **Devin Prompt:**
> "Add a global exception handling middleware to all five microservices (Identity, Customer, Order, Product, Notification) and the API Gateway. Create a shared `ExceptionHandlingMiddleware` class in `Shared.Infrastructure/Middleware/` that catches unhandled exceptions and returns RFC 7807 `ProblemDetails` responses. Register this middleware in each service's `Program.cs`. Use `ILogger` to log the exception details. Return 500 for unhandled exceptions with no stack trace in Production mode."

---

### 1.2 Wire CorrelationId Middleware and Serilog (OB-1, OB-2)

**Gaps**: OB-1, OB-2 | **Severity**: High | **Effort**: Small

> **Devin Prompt:**
> "Configure Serilog in all five microservices and the API Gateway. In each service's `Program.cs`, add `builder.Host.UseSerilog()` with console and structured JSON sinks. Enrich logs with the `X-Correlation-ID` from `CorrelationIdMiddleware`. Register `CorrelationIdMiddleware` in the middleware pipeline of every service (`app.UseMiddleware<CorrelationIdMiddleware>()`). Make sure Serilog configuration reads from `appsettings.json` Serilog section. Add comments explaining the changes."

---

### 1.3 Externalize Secrets from Source Code (SE-1)

**Gaps**: SE-1 | **Severity**: Critical | **Effort**: Small

> **Devin Prompt:**
> "Remove all hardcoded database passwords and credentials from `appsettings.json` files across all services. Replace connection strings with placeholder values that reference environment variables (e.g., `Host=localhost;Database=identitydb;Username=postgres;Password=`). Update `docker-compose.yml` to use a `.env` file for `POSTGRES_PASSWORD` and `RABBITMQ_DEFAULT_PASS`. Add a `.env.example` file with placeholder values and add `.env` to `.gitignore`. Add comments explaining the changes."

---

### 1.4 Add Input Validation (SE-3, EH-4)

**Gaps**: SE-3, EH-4 | **Severity**: High / Medium | **Effort**: Small

> **Devin Prompt:**
> "Add input validation to the Notification service's `OrderPlacedEventDto`. Install `FluentValidation.AspNetCore` or use Data Annotations to validate that `OrderId` and `CustomerId` are non-empty GUIDs, `TotalAmount` is greater than zero, and `PlacedAt` is not in the future. Register the validator in `Program.cs`. Return `400 Bad Request` with `ProblemDetails` for validation failures. Add comments explaining the validation rules."

---

### 1.5 Fix Docker Compose Health Check Dependencies (RE-2)

**Gaps**: RE-2 | **Severity**: High | **Effort**: Small

> **Devin Prompt:**
> "Update `docker-compose.yml` to add health checks for the `postgres` and `rabbitmq` services. Use `pg_isready` for PostgreSQL and `rabbitmq-diagnostics -q ping` for RabbitMQ. Change all service `depends_on` entries to use `condition: service_healthy` instead of the simple form. This ensures services don't start until infrastructure is ready. Add comments explaining the health check configuration."

---

### 1.6 Add Event Processing Idempotency (RE-6)

**Gaps**: RE-6 | **Severity**: Medium | **Effort**: Small

> **Devin Prompt:**
> "Add idempotency checking to `OrderEventConsumer.HandleOrderPlaced()` in the Notification service. Before creating a new notification, query the repository to check if a notification with the same `OrderId` and `Type = OrderConfirmation` already exists. If it does, return the existing notification instead of creating a duplicate. Add a `GetByOrderIdAndTypeAsync` method to `INotificationRepository` and implement it in `NotificationRepository`. Add comments explaining the idempotency logic."

---

### 1.7 Fix Solution File Build (CO-3)

**Gaps**: CO-3 | **Severity**: Low | **Effort**: Small

> **Devin Prompt:**
> "Fix the `Microservices.sln` solution file by adding the missing `ProjectConfigurationPlatforms` section in the `Global` block. Add `Debug|Any CPU` and `Release|Any CPU` build configurations for every project GUID listed in the solution file. This allows the entire solution to be built with `dotnet build Microservices.sln`."

---

## Phase 2 — Important (High Severity / Medium Effort)

These items require more work but address significant architectural gaps.

### 2.1 Create Test Infrastructure and Unit Tests (TS-1, TS-2)

**Gaps**: TS-1, TS-2 | **Severity**: Critical / High | **Effort**: Large

> **Devin Prompt:**
> "Create test projects for the Notification service: `Notification.Domain.Tests` and `Notification.API.Tests`. Use xUnit as the test framework and Moq for mocking. For `Notification.Domain.Tests`, add unit tests for `OrderNotification` entity (status transitions, property defaults). For `Notification.API.Tests`, add unit tests for `NotificationRenderer` (currency formatting, HTML rendering for `OrderConfirmation`), and `OrderEventConsumer` (happy path, idempotency). Use `Microsoft.EntityFrameworkCore.InMemory` for repository tests. Add the test projects to the solution file. Add comments explaining what each test covers."

---

### 2.2 Implement Authentication and Authorization (SE-2)

**Gaps**: SE-2 | **Severity**: Critical | **Effort**: Large

> **Devin Prompt:**
> "Implement JWT Bearer authentication across all microservices. In the Identity service, add a `POST /api/identity/token` endpoint that issues JWT tokens (use a shared signing key from configuration). In each downstream service's `Program.cs`, add `builder.Services.AddAuthentication().AddJwtBearer()` with validation parameters. Protect all non-health-check endpoints with `[Authorize]`. Configure the API Gateway to forward Authorization headers. Add a `JwtSettings` section to `appsettings.json` for each service. Add comments explaining the auth setup."

---

### 2.3 Add Retry Policies and Circuit Breakers (RE-1)

**Gaps**: RE-1 | **Severity**: High | **Effort**: Medium

> **Devin Prompt:**
> "Add Polly resilience policies to the microservices. Install `Microsoft.Extensions.Http.Resilience` in `Shared.Infrastructure`. Create a shared extension method `AddResilientHttpClient()` that configures retry (3 attempts with exponential backoff), circuit breaker (break after 5 failures for 30 seconds), and timeout (10 seconds) policies. Register this in each service's `Program.cs` for any `HttpClient` used for inter-service communication. Also add EF Core retry logic by configuring `options.UseNpgsql(..., o => o.EnableRetryOnFailure())` in each service's DbContext registration. Add comments explaining the resilience configuration."

---

### 2.4 Add OpenTelemetry Distributed Tracing (OB-3, OB-4)

**Gaps**: OB-3, OB-4 | **Severity**: Medium | **Effort**: Medium

> **Devin Prompt:**
> "Add OpenTelemetry distributed tracing to all microservices. Install `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Instrumentation.AspNetCore`, `OpenTelemetry.Instrumentation.EntityFrameworkCore`, and `OpenTelemetry.Exporter.Console` in `Shared.Infrastructure`. Create a shared `AddObservability()` extension method that configures tracing with ASP.NET Core and EF Core instrumentation. Register it in each service's `Program.cs`. Add the `X-Correlation-ID` as a baggage item in spans. For development, use the console exporter; add a TODO comment for Jaeger/OTLP exporter in production. Add comments explaining the tracing setup."

---

### 2.5 Replace EnsureCreated with EF Core Migrations (RE-3)

**Gaps**: RE-3 | **Severity**: Medium | **Effort**: Medium

> **Devin Prompt:**
> "Replace `db.Database.EnsureCreated()` in the Notification service's `Program.cs` with proper EF Core migrations. Generate an initial migration using `dotnet ef migrations add InitialCreate` in the `Notification.Infrastructure` project. Update `Program.cs` to call `db.Database.Migrate()` at startup instead. Add a similar migration setup for Identity, Customer, Order, and Product services (even though their DbContexts have no entities yet, this establishes the pattern). Add comments explaining the migration approach."

---

### 2.6 Add Contract Tests for Shared Events (TS-3)

**Gaps**: TS-3 | **Severity**: Medium | **Effort**: Medium

> **Devin Prompt:**
> "Create a `Shared.Contracts.Tests` project with xUnit. Add contract tests that serialize and deserialize `OrderPlacedEvent` to JSON, verifying all properties round-trip correctly. Add tests for edge cases: null GUIDs, zero amounts, DateTime.MinValue. This ensures the event schema stays consistent across services. Add the test project to the solution file. Add comments explaining what the contract tests verify."

---

## Phase 3 — Polish (Lower Severity)

These items improve developer experience and production readiness.

### 3.1 Add API Versioning (AD-1)

**Gaps**: AD-1 | **Severity**: Medium | **Effort**: Small

> **Devin Prompt:**
> "Add API versioning to all microservices using `Asp.Versioning.Http`. Install the package in each API project. Configure URL segment versioning with `v1` as the default version. Update route templates from `[Route("api/[controller]")]` to `[Route("api/v{version:apiVersion}/[controller]")]`. Update the YARP gateway routes to include the version segment. Add comments explaining the versioning strategy."

---

### 3.2 Add Pagination Metadata (AD-2)

**Gaps**: AD-2 | **Severity**: Medium | **Effort**: Small

> **Devin Prompt:**
> "Add pagination metadata to the Notification service's `GET /api/notification` endpoint. Create a `PagedResponse<T>` wrapper class in `Shared.Contracts/DTOs/` with properties: `Items`, `Page`, `PageSize`, `TotalCount`, `TotalPages`, `HasNextPage`, `HasPreviousPage`. Update `INotificationRepository` to add a `GetTotalCountAsync()` method. Update the controller to return the `PagedResponse<T>` envelope. Add comments explaining the pagination structure."

---

### 3.3 Add Deep Health Checks (OB-5)

**Gaps**: OB-5 | **Severity**: Low | **Effort**: Small

> **Devin Prompt:**
> "Enhance health check endpoints in all microservices to include dependency checks. For database-backed services, add `AddNpgsql()` health check that verifies database connectivity. For services that depend on RabbitMQ, add `AddRabbitMQ()` health check. Use the `AspNetCore.HealthChecks.NpgSql` and `AspNetCore.HealthChecks.Rabbitmq` NuGet packages. Expose detailed health check results as JSON at `/healthz`. Add a liveness probe at `/healthz/live` and readiness probe at `/healthz/ready`. Add comments explaining the health check setup."

---

### 3.4 Add Rate Limiting to API Gateway (SE-5)

**Gaps**: SE-5 | **Severity**: Medium | **Effort**: Small

> **Devin Prompt:**
> "Add rate limiting to the API Gateway using ASP.NET Core's built-in `RateLimiter` middleware. Configure a fixed-window rate limit of 100 requests per minute per IP address. Add `builder.Services.AddRateLimiter()` and `app.UseRateLimiter()` in the gateway's `Program.cs`. Return `429 Too Many Requests` with a `Retry-After` header when limits are exceeded. Add comments explaining the rate limiting configuration."

---

### 3.5 Add HTTPS and TLS Configuration (SE-4)

**Gaps**: SE-4 | **Severity**: Medium | **Effort**: Small

> **Devin Prompt:**
> "Add HTTPS redirect middleware and configure TLS for all microservices. In each service's `Program.cs`, add `app.UseHttpsRedirection()` for non-Development environments. Update Dockerfiles to expose HTTPS ports alongside HTTP ports. Add a `Kestrel` section in `appsettings.Production.json` for certificate configuration. Update the API Gateway's YARP configuration to use HTTPS addresses for downstream services in production. Add comments explaining the TLS configuration."

---

### 3.6 Add Typed Response DTOs (AD-3)

**Gaps**: AD-3 | **Severity**: Medium | **Effort**: Small

> **Devin Prompt:**
> "Replace anonymous objects in the Notification controller with typed response DTOs. Create `NotificationSummaryDto` (for list endpoint) and `NotificationDetailDto` (for get-by-id endpoint) in `Shared.Contracts/DTOs/`. Map `OrderNotification` entities to these DTOs in the controller. This improves OpenAPI documentation accuracy and provides compile-time safety. Add comments explaining the DTO structure."

---

### 3.7 Add Graceful Shutdown (RE-5)

**Gaps**: RE-5 | **Severity**: Low | **Effort**: Small

> **Devin Prompt:**
> "Add graceful shutdown handling to all microservices. In each service's `Program.cs`, register an `IHostApplicationLifetime.ApplicationStopping` callback that logs a shutdown warning and allows in-flight requests to drain (5-second timeout). For the Notification service, ensure any pending database writes are flushed. Add a `SIGTERM` handler for Docker container stop scenarios. Add comments explaining the shutdown behavior."

---

## Implementation Priority Matrix

```
                     LOW EFFORT          MEDIUM EFFORT         LARGE EFFORT
                ┌──────────────────┬──────────────────┬──────────────────┐
   CRITICAL     │ SE-1 (secrets)   │                  │ CO-1 (scaffolds) │
                │                  │                  │ SE-2 (auth)      │
                │                  │                  │ TS-1 (tests)     │
                ├──────────────────┼──────────────────┼──────────────────┤
   HIGH         │ EH-1/2 (errors)  │ RE-1 (resilience)│                  │
                │ OB-1/2 (logging) │ TS-2 (test infra)│                  │
                │ SE-3 (validation)│                  │                  │
                │ RE-2 (compose)   │                  │                  │
                ├──────────────────┼──────────────────┼──────────────────┤
   MEDIUM       │ AD-1 (versions)  │ OB-3/4 (tracing) │                  │
                │ AD-2 (pagination)│ RE-3 (migrations)│                  │
                │ AD-3 (DTOs)      │ TS-3 (contracts) │                  │
                │ SE-5 (rate limit)│                  │                  │
                │ RE-6 (idempotent)│                  │                  │
                ├──────────────────┼──────────────────┼──────────────────┤
   LOW          │ CO-3 (sln fix)   │                  │                  │
                │ OB-5 (health)    │                  │                  │
                │ RE-5 (shutdown)  │                  │                  │
                └──────────────────┴──────────────────┴──────────────────┘
```

---

## Estimated Total Effort

| Phase | Items | Estimated Effort |
|-------|-------|-----------------|
| Phase 1 — Quick Wins | 7 items | 1–2 days |
| Phase 2 — Important | 6 items | 3–5 days |
| Phase 3 — Polish | 7 items | 2–3 days |
| **Total** | **20 items** | **6–10 days** |
