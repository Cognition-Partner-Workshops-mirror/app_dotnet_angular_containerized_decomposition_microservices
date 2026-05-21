# Gap Analysis — Decomposed .NET Microservices

> Comparing the current codebase against engineering best practices across seven categories.
> Each gap is rated by **Severity** (Critical / High / Medium / Low) and **Effort** (Small / Medium / Large).

---

## 1. Code Organization

### 1.1 What's Done Well

- Clean Architecture three-layer pattern (API / Domain / Infrastructure) applied consistently
  across all five services.
- Shared libraries (`Shared.Contracts`, `Shared.Infrastructure`) extract cross-cutting concerns.
- Solution file groups projects by service using solution folders.
- Database-per-service pattern enforced via separate connection strings.

### 1.2 Gaps

| # | Gap | Detail | Severity | Effort |
|---|-----|--------|----------|--------|
| CO-1 | **Four of five services are empty scaffolds** | Identity, Customer, Order, and Product have no domain entities, no repository interfaces, no business logic, and empty DbContexts. Only Notification is implemented. | Critical | Large |
| CO-2 | **Missing solution-level ProjectConfigurationPlatforms** | The `.sln` file is missing `ProjectConfigurationPlatforms` in the `Global` section, which prevents `dotnet build Microservices.sln` from building all projects. Individual `.csproj` files must be built separately. | Medium | Small |
| CO-3 | **CorrelationIdMiddleware not registered** | `Shared.Infrastructure` provides `CorrelationIdMiddleware` but no service's `Program.cs` adds it to the middleware pipeline. The shared library is referenced but unused. | High | Small |
| CO-4 | **Serilog not configured** | `Shared.Infrastructure` depends on `Serilog.AspNetCore` but no service configures Serilog in `Program.cs`. All services use default `Microsoft.Extensions.Logging`. | Medium | Small |
| CO-5 | **No shared DI registration extensions** | Each service manually wires DbContext, controllers, Swagger, etc. A `Shared.Infrastructure` extension method (e.g., `AddSharedInfrastructure()`) would reduce duplication. | Low | Small |

---

## 2. Error Handling

### 2.1 What's Done Well

- Notification controller returns appropriate HTTP status codes (`404 NotFound`, `201 Created`).

### 2.2 Gaps

| # | Gap | Detail | Severity | Effort |
|---|-----|--------|----------|--------|
| EH-1 | **No global exception handling middleware** | No service registers `UseExceptionHandler()` or a custom exception-handling middleware. Unhandled exceptions will return raw 500 responses with stack traces in development. | Critical | Small |
| EH-2 | **No Problem Details (RFC 9457) responses** | ASP.NET Core's `AddProblemDetails()` is not configured. Error responses are not machine-readable. | High | Small |
| EH-3 | **No domain exception types** | No custom exception classes (e.g., `NotFoundException`, `ValidationException`). All services rely on framework defaults. | Medium | Medium |
| EH-4 | **No input validation** | The `OrderPlacedEventDto` POST endpoint has no model validation (`[Required]`, `FluentValidation`, etc.). Invalid payloads could produce cryptic errors. | High | Small |
| EH-5 | **Notification service swallows rendering failures** | If `RenderNotification()` throws, the exception bubbles unhandled. No try-catch, no status update to `NotificationStatus.Failed`. | High | Small |

---

## 3. Testing

### 3.1 What's Done Well

- *(Nothing to report — no test projects exist.)*

### 3.2 Gaps

| # | Gap | Detail | Severity | Effort |
|---|-----|--------|----------|--------|
| TE-1 | **Zero test projects** | No unit, integration, or contract test projects exist in the solution. | Critical | Large |
| TE-2 | **No integration test infrastructure** | No `WebApplicationFactory<>`, no `Testcontainers` for PostgreSQL, no in-memory DB test setup. | Critical | Large |
| TE-3 | **No contract / Pact tests** | No consumer-driven contract tests for the `OrderPlacedEvent` between Order → Notification. Schema drift is undetectable. | High | Medium |
| TE-4 | **No CI pipeline definition** | No `.github/workflows/`, `azure-pipelines.yml`, or `Jenkinsfile`. Builds and tests are not automated. | Critical | Medium |

---

## 4. Security

### 4.1 What's Done Well

- `.gitignore` excludes `.env`, `.env.local`, and local appsettings override files.
- Nullable reference types enabled (`<Nullable>enable</Nullable>`) across all projects.

### 4.2 Gaps

| # | Gap | Detail | Severity | Effort |
|---|-----|--------|----------|--------|
| SE-1 | **Hardcoded database credentials in source** | `appsettings.json` and `docker-compose.yml` contain plaintext `Username=postgres;Password=postgres`. | Critical | Small |
| SE-2 | **No authentication or authorization** | No `[Authorize]` attributes, no JWT/OAuth configuration, no authentication middleware. All endpoints are publicly accessible. | Critical | Large |
| SE-3 | **No HTTPS enforcement** | `ASPNETCORE_URLS` is set to `http://+:PORT` in all Dockerfiles. No TLS termination at any layer. | High | Medium |
| SE-4 | **No input sanitization** | HTML rendering in `NotificationRenderer` interpolates user data without encoding. Potential XSS vector if notification data is viewed in a browser. | High | Small |
| SE-5 | **No rate limiting** | The API gateway has YARP configured but no rate-limiting policies. The README mentions rate limiting as intended but it is not implemented. | Medium | Small |
| SE-6 | **No dependency vulnerability scanning** | No `dotnet list package --vulnerable` in CI, no Dependabot/Renovate configuration. | Medium | Small |
| SE-7 | **RabbitMQ default credentials** | `guest/guest` used for RabbitMQ in Docker Compose. | Medium | Small |

---

## 5. API Design

### 5.1 What's Done Well

- Swagger/OpenAPI enabled for all services in development mode.
- Notification service returns `201 Created` with `CreatedAtAction` for POST.
- Guid-typed route constraints (`{id:guid}`) on Notification endpoints.
- Pagination supported on `GET /api/notification` (`?page=1&pageSize=20`).

### 5.2 Gaps

| # | Gap | Detail | Severity | Effort |
|---|-----|--------|----------|--------|
| AD-1 | **No API versioning** | No `Asp.Versioning.Http` or URL/header-based versioning configured. Breaking changes will disrupt consumers. | High | Medium |
| AD-2 | **Pagination missing total count** | `GET /api/notification` returns a flat array without `totalCount`, `page`, or `pageSize` metadata. Clients cannot calculate total pages. | Medium | Small |
| AD-3 | **Inconsistent route casing** | Gateway routes use plural nouns (`/api/customers`), but downstream controllers use `[Route("api/[controller]")]` which produces singular names (`/api/customer`). The YARP path-stripping masks this, but direct service access exposes the inconsistency. | Medium | Small |
| AD-4 | **No filtering or sorting** | No query parameters for filtering by status, date range, or sorting on any list endpoint. | Low | Medium |
| AD-5 | **No response envelope / consistent shape** | Scaffold endpoints return ad-hoc anonymous objects. No shared `ApiResponse<T>` wrapper. | Medium | Small |
| AD-6 | **No OpenAPI annotations** | Only the Notification preview endpoint has `/// <summary>` XML docs. Other endpoints lack `[ProducesResponseType]` attributes. | Low | Small |

---

## 6. Observability

### 6.1 What's Done Well

- Health-check endpoints (`/healthz`) registered on all services including the gateway.
- `CorrelationIdMiddleware` written (awaiting pipeline registration).
- Structured logging with placeholder syntax in `OrderEventConsumer`.

### 6.2 Gaps

| # | Gap | Detail | Severity | Effort |
|---|-----|--------|----------|--------|
| OB-1 | **CorrelationIdMiddleware not wired** | Written in `Shared.Infrastructure` but never added to any service's middleware pipeline. Request tracing across services is non-functional. | High | Small |
| OB-2 | **No structured logging provider** | Serilog is a dependency but not configured. Default console logger has no JSON output, no enrichers, no sink configuration. | High | Small |
| OB-3 | **Health checks are basic** | Only the default liveness probe is registered. No readiness probes, no database health checks (`AddNpgsql()`), no RabbitMQ health checks. | Medium | Small |
| OB-4 | **No distributed tracing (OpenTelemetry)** | No `OpenTelemetry.Exporter.*` packages. No trace context propagation beyond the custom correlation ID header. | Medium | Medium |
| OB-5 | **No metrics endpoint** | No Prometheus `/metrics` endpoint or `OpenTelemetry.Metrics`. Cannot monitor request rates, latencies, or error rates. | Medium | Medium |
| OB-6 | **No centralized logging sink** | Logs only go to stdout. No ELK, Seq, or cloud logging integration. | Low | Medium |

---

## 7. Resilience

### 7.1 What's Done Well

- Database-per-service pattern isolates data store failures.
- Notification service auto-creates its database on startup (`EnsureCreated()`).

### 7.2 Gaps

| # | Gap | Detail | Severity | Effort |
|---|-----|--------|----------|--------|
| RE-1 | **No retry / circuit-breaker policies** | No Polly or `Microsoft.Extensions.Http.Resilience`. Inter-service calls and DB operations have no retry logic. | Critical | Medium |
| RE-2 | **No RabbitMQ consumer implementation** | RabbitMQ is declared in Docker Compose but no service has a `MassTransit`, `RabbitMQ.Client`, or other messaging library. The Notification service uses an HTTP fallback. | Critical | Large |
| RE-3 | **No graceful shutdown handling** | No `IHostApplicationLifetime` usage, no drain periods. In-flight requests will be dropped on container restart. | Medium | Small |
| RE-4 | **No database migration strategy** | Notification uses `EnsureCreated()` which cannot handle schema evolution. Other services have no DB initialization at all. No EF Core migrations. | High | Medium |
| RE-5 | **No idempotency on event consumption** | `OrderEventConsumer.HandleOrderPlaced()` creates a new notification on every call with no duplicate check. Reprocessed events will create duplicate records. | High | Small |
| RE-6 | **Docker Compose lacks health-check probes** | `depends_on` only waits for container start, not readiness. Notification may start before PostgreSQL accepts connections. | Medium | Small |
| RE-7 | **No timeout configuration** | No `HttpClient` timeout policies, no database command timeouts configured. | Medium | Small |

---

## Summary Table

| Category | Critical | High | Medium | Low | Total |
|----------|----------|------|--------|-----|-------|
| Code Organization | 1 | 1 | 2 | 1 | 5 |
| Error Handling | 1 | 3 | 1 | 0 | 5 |
| Testing | 3 | 1 | 0 | 0 | 4 |
| Security | 2 | 2 | 3 | 0 | 7 |
| API Design | 0 | 1 | 3 | 2 | 6 |
| Observability | 0 | 2 | 3 | 1 | 6 |
| Resilience | 2 | 2 | 3 | 0 | 7 |
| **Total** | **9** | **12** | **15** | **4** | **40** |
