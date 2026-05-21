# Remediation Roadmap — Decomposed .NET Microservices

> Actionable plan to close the 40 gaps identified in `GAP_ANALYSIS.md`.
> Each item includes a **Devin prompt** that can be executed directly.

---

## Phase 1 — Quick Wins (High Severity / Low Effort)

*Target: 1–2 sprints. Fixes foundational issues without large refactors.*

### 1.1 Add Global Exception Handling Middleware (EH-1, EH-2)

**Gap refs:** EH-1 (Critical/Small), EH-2 (High/Small)

Add `UseExceptionHandler` with Problem Details (RFC 9457) to every service.

```
Devin prompt:
Add global exception handling to all five microservices and the API gateway in this repo.
In each service's Program.cs, register `builder.Services.AddProblemDetails()` and add
`app.UseExceptionHandler()` before `app.MapControllers()`. In development mode, include
exception details in the Problem Details response. In production, return a generic
"Internal Server Error" message. Use the shared Shared.Infrastructure project to create a
reusable `ExceptionHandlingMiddleware` that logs the exception with Serilog, maps common
domain exceptions (NotFoundException → 404, ValidationException → 400) to HTTP status codes,
and returns a `ProblemDetails` JSON response. Register this middleware in all services.
```

---

### 1.2 Wire CorrelationIdMiddleware in All Services (OB-1, CO-3)

**Gap refs:** OB-1 (High/Small), CO-3 (High/Small)

The middleware exists but is never registered.

```
Devin prompt:
In every service's Program.cs (Identity, Customer, Order, Product, Notification, and
ApiGateway), register `Shared.Infrastructure.Middleware.CorrelationIdMiddleware` in the
middleware pipeline. Add `app.UseMiddleware<CorrelationIdMiddleware>();` before
`app.MapControllers()` (or `app.MapReverseProxy()` for the gateway). Add the required
`using Shared.Infrastructure.Middleware;` import. Verify the middleware is called by running
a curl request and checking that the `X-Correlation-ID` response header is present.
```

---

### 1.3 Configure Serilog Structured Logging (OB-2, CO-4)

**Gap refs:** OB-2 (High/Small), CO-4 (Medium/Small)

```
Devin prompt:
Configure Serilog as the logging provider in all services. In each Program.cs, add
`builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration)
.Enrich.FromLogContext().Enrich.WithProperty("ServiceName", "<service-name>")
.WriteTo.Console(new RenderedCompactJsonFormatter()));`
Add the `Serilog.Sinks.Console` NuGet package to Shared.Infrastructure.csproj.
Update appsettings.json in each service with a "Serilog" configuration section that sets
minimum log levels per namespace. Remove the default "Logging" section.
```

---

### 1.4 Add Input Validation to Notification Event Endpoint (EH-4)

**Gap refs:** EH-4 (High/Small)

```
Devin prompt:
Add input validation to the `POST /api/notification/events/order-placed` endpoint.
Install `FluentValidation.AspNetCore` in Notification.API.csproj. Create a validator class
`OrderPlacedEventDtoValidator` in a new `Validators/` folder that validates:
- OrderId is not empty
- CustomerId is not empty
- TotalAmount is greater than zero
- PlacedAt is not in the future
Register FluentValidation in Program.cs with `builder.Services.AddFluentValidationAutoValidation()`.
Add `[Required]` data annotations to the DTO as a fallback. Return a 400 Bad Request with
Problem Details for validation failures.
```

---

### 1.5 Add Rendering Error Handling and Idempotency (EH-5, RE-5)

**Gap refs:** EH-5 (High/Small), RE-5 (High/Small)

```
Devin prompt:
In `OrderEventConsumer.HandleOrderPlaced()`, wrap the rendering call in a try-catch.
If rendering fails, set `notification.Status = NotificationStatus.Failed`, persist the
notification, and log the error. Also add idempotency: before creating a new notification,
check `_repository.GetByOrderIdAsync(orderEvent.OrderId)` and if a notification with
status != Failed already exists, return it instead of creating a duplicate. Add the
`GetByOrderIdAsync` result check before the `AddAsync` call.
```

---

### 1.6 Sanitize HTML Output in NotificationRenderer (SE-4)

**Gap refs:** SE-4 (High/Small)

```
Devin prompt:
In `NotificationRenderer.RenderOrderConfirmation()`, HTML-encode all interpolated values
that come from external data: `notification.CustomerName`, `notification.CustomerEmail`,
and `notification.OrderId`. Use `System.Net.WebUtility.HtmlEncode()` to escape these values
before interpolating them into the HTML template. This prevents XSS if notification previews
are viewed in a browser.
```

---

### 1.7 Externalize Secrets from Source Code (SE-1, SE-7)

**Gap refs:** SE-1 (Critical/Small), SE-7 (Medium/Small)

```
Devin prompt:
Remove hardcoded database passwords from all `appsettings.json` files. Replace
connection strings with placeholder values that reference environment variables:
`"DefaultConnection": "Host=localhost;Database=<dbname>;Username=postgres;Password="`.
Add a comment in each appsettings.json noting that the password should be provided via
the `ConnectionStrings__DefaultConnection` environment variable. In docker-compose.yml,
move sensitive values (POSTGRES_PASSWORD, RABBITMQ_DEFAULT_PASS, connection string passwords)
to a `.env.example` file with placeholder values and update docker-compose.yml to use
`${POSTGRES_PASSWORD}` variable interpolation. Add `.env.example` to the repo and ensure
`.env` remains in `.gitignore`.
```

---

### 1.8 Fix Solution File Build Configuration (CO-2)

**Gap refs:** CO-2 (Medium/Small)

```
Devin prompt:
Fix the `src/Microservices.sln` file so that `dotnet build Microservices.sln` works.
Add the missing `ProjectConfigurationPlatforms` section under `GlobalSection` in the
`Global` block. For each project GUID already in the file, add entries for
`Debug|Any CPU.ActiveCfg`, `Debug|Any CPU.Build.0`, `Release|Any CPU.ActiveCfg`, and
`Release|Any CPU.Build.0`. Verify by running `dotnet build src/Microservices.sln` and
confirming all projects compile successfully.
```

---

### 1.9 Add Rate Limiting to API Gateway (SE-5)

**Gap refs:** SE-5 (Medium/Small)

```
Devin prompt:
Add rate limiting to the API Gateway service. In ApiGateway/Program.cs, register
`builder.Services.AddRateLimiter(options => { ... })` with a fixed-window policy: 100
requests per minute per client IP. Add `app.UseRateLimiter()` before `app.MapReverseProxy()`.
Use `Microsoft.AspNetCore.RateLimiting` which is built into ASP.NET Core 10. Apply the
rate limiter as the default policy. Return 429 Too Many Requests with a Retry-After header.
```

---

### 1.10 Add Docker Compose Health Checks (RE-6)

**Gap refs:** RE-6 (Medium/Small)

```
Devin prompt:
Add health check configurations to docker-compose.yml. For the `postgres` service, add a
healthcheck using `pg_isready -U postgres`. For `rabbitmq`, use
`rabbitmq-diagnostics -q ping`. For each application service, add a healthcheck using
`curl -f http://localhost:<port>/healthz || exit 1`. Update `depends_on` for each
application service to use `condition: service_healthy` instead of just listing the
dependency. This ensures services start only after their dependencies are truly ready.
```

---

## Phase 2 — Important (High Severity / Medium Effort)

*Target: 2–4 sprints. Major feature gaps and architectural hardening.*

### 2.1 Implement RabbitMQ Messaging with MassTransit (RE-2)

**Gap refs:** RE-2 (Critical/Large)

```
Devin prompt:
Integrate MassTransit with RabbitMQ for async messaging between services. Install
`MassTransit.RabbitMQ` in Shared.Infrastructure and each API project. In
Shared.Infrastructure, create an extension method `AddSharedMessaging(IServiceCollection,
IConfiguration)` that configures MassTransit with the RabbitMQ transport using connection
settings from `appsettings.json` under a "RabbitMQ" section. In the Order service, publish
an `OrderPlacedEvent` after order creation. In the Notification service, create a
`OrderPlacedEventConsumer : IConsumer<OrderPlacedEvent>` that replaces the current HTTP
fallback. Register consumers in Program.cs. Keep the HTTP POST endpoint as an alternative
for local testing. Add RabbitMQ connection configuration to all appsettings.json files and
docker-compose environment variables.
```

---

### 2.2 Migrate Identity Service Domain from Monolith (CO-1 — partial)

**Gap refs:** CO-1 (Critical/Large)

```
Devin prompt:
Migrate the Identity service from scaffold to a working implementation. Reference the
source monolith at https://github.com/Cognition-Partner-Workshops/app_dotnet_angular_containerized_decomposition_monolith
for the original domain models. Create the following in Identity.Domain:
- Entity classes: `ApplicationUser`, `ApplicationRole`, `UserClaim`
- Interface: `IUserRepository`, `IRoleRepository`
In Identity.Infrastructure:
- Add DbSet properties to IdentityDbContext for all entities
- Configure entity mappings in OnModelCreating
- Implement repository classes
In Identity.API:
- Add CRUD endpoints: register, login, get user, update user, list roles, assign role
- Wire up DI for repositories
- Add JWT token generation and validation using Microsoft.AspNetCore.Authentication.JwtBearer
Add EnsureCreated() in Program.cs for development. Follow the patterns established by the
Notification service.
```

---

### 2.3 Migrate Customer, Order, and Product Services (CO-1 — remaining)

**Gap refs:** CO-1 (Critical/Large)

```
Devin prompt:
Migrate the remaining three scaffold services (Customer, Order, Product) from the monolith.
For each service, reference the source monolith at
https://github.com/Cognition-Partner-Workshops/app_dotnet_angular_containerized_decomposition_monolith
and:
1. Create domain entity classes in <Service>.Domain/Entities/ matching the monolith models
2. Create repository interfaces in <Service>.Domain/Interfaces/
3. Add DbSet properties and entity configuration to <Service>DbContext
4. Implement repository classes in <Service>.Infrastructure/Repositories/
5. Add full CRUD controller endpoints (GET all with pagination, GET by id, POST create,
   PUT update, DELETE) following the Notification service patterns
6. Wire up DI in Program.cs
7. Add EnsureCreated() for development database initialization
Ensure the Order service includes logic to publish OrderPlacedEvent after order creation.
```

---

### 2.4 Add Authentication and Authorization (SE-2)

**Gap refs:** SE-2 (Critical/Large)

```
Devin prompt:
Add JWT-based authentication and authorization across all services. Install
`Microsoft.AspNetCore.Authentication.JwtBearer` in each API project. In
Shared.Infrastructure, create an extension method `AddSharedAuthentication(IServiceCollection,
IConfiguration)` that configures JWT Bearer authentication with settings from a "Jwt"
configuration section (Issuer, Audience, SecretKey). In each service's Program.cs, call
this extension and add `app.UseAuthentication()` and `app.UseAuthorization()` to the
middleware pipeline. Add `[Authorize]` to all controller endpoints except health checks.
The Identity service should have a `POST /api/identity/login` endpoint that issues JWT
tokens. Configure the API Gateway to forward the Authorization header to downstream services.
Add JWT configuration to all appsettings.json files.
```

---

### 2.5 Create Unit and Integration Test Projects (TE-1, TE-2)

**Gap refs:** TE-1 (Critical/Large), TE-2 (Critical/Large)

```
Devin prompt:
Create test projects for the Notification service as the testing template for all services.
1. Create `tests/Notification.UnitTests/` with xUnit. Add tests for:
   - NotificationRenderer.FormatCurrency() — verify cents-to-dollars conversion
   - NotificationRenderer.RenderNotification() — verify HTML output for each NotificationType
   - OrderEventConsumer.HandleOrderPlaced() — mock INotificationRepository, verify entity creation
2. Create `tests/Notification.IntegrationTests/` with xUnit and `Microsoft.AspNetCore.Mvc.Testing`.
   - Use `WebApplicationFactory<Program>` with an in-memory or Testcontainers PostgreSQL database.
   - Test the full POST /events/order-placed → GET /{id} → GET /{id}/preview flow.
   - Test pagination on GET /api/notification.
   - Test 404 responses for non-existent IDs.
3. Add both test projects to Microservices.sln.
4. Verify all tests pass with `dotnet test`.
```

---

### 2.6 Add CI Pipeline (TE-4)

**Gap refs:** TE-4 (Critical/Medium)

```
Devin prompt:
Create a GitHub Actions CI pipeline at `.github/workflows/ci.yml` that:
1. Triggers on push to main and on pull requests.
2. Uses `actions/setup-dotnet@v4` with .NET 10.
3. Runs `dotnet restore` for all projects.
4. Runs `dotnet build` for all projects with `--no-restore` and treat warnings as errors.
5. Runs `dotnet test` with code coverage collection (`--collect:"XPlat Code Coverage"`).
6. Uploads coverage reports as artifacts.
7. Runs `dotnet format --verify-no-changes` to enforce code formatting.
8. Builds all Dockerfiles to verify container builds work.
Add a step that runs `dotnet list package --vulnerable` and fails if any known-vulnerable
packages are found (SE-6).
```

---

### 2.7 Add API Versioning (AD-1)

**Gap refs:** AD-1 (High/Medium)

```
Devin prompt:
Add API versioning to all services using `Asp.Versioning.Http` and `Asp.Versioning.Mvc`.
Install both packages in each API project. In Shared.Infrastructure, create an extension
method `AddSharedApiVersioning(IServiceCollection)` that configures URL segment versioning
with a default version of 1.0. Update all controller routes from `[Route("api/[controller]")]`
to `[Route("api/v{version:apiVersion}/[controller]")]` and add `[ApiVersion("1.0")]`.
Update the YARP gateway routes to include the version segment. Add Swagger configuration
to show versions in the OpenAPI spec.
```

---

### 2.8 Add Retry and Circuit-Breaker Policies (RE-1)

**Gap refs:** RE-1 (Critical/Medium)

```
Devin prompt:
Add resilience policies using `Microsoft.Extensions.Http.Resilience` and Polly v8.
In Shared.Infrastructure, create a `ResilienceExtensions` class with:
1. `AddResilientHttpClient(IServiceCollection, string name)` — configures an HttpClient
   with retry (3 attempts, exponential backoff), circuit breaker (5 failures, 30s break),
   and timeout (10s) policies.
2. `AddResilientDbContext<TContext>(IServiceCollection, string connectionString)` — wraps
   EF Core with retry on transient PostgreSQL failures using `EnableRetryOnFailure(3)`.
Register resilient DB contexts in all services. Add resilient HTTP clients for any
inter-service communication. Log all retry attempts and circuit-breaker state changes.
```

---

### 2.9 Add EF Core Migrations (RE-4)

**Gap refs:** RE-4 (High/Medium)

```
Devin prompt:
Replace `EnsureCreated()` with proper EF Core migrations for all services. For each service:
1. Run `dotnet ef migrations add InitialCreate -p <Infrastructure.csproj> -s <API.csproj>`
   to generate the initial migration.
2. In Program.cs, replace `db.Database.EnsureCreated()` with
   `db.Database.MigrateAsync()` to auto-apply pending migrations on startup.
3. Add a section in the README documenting how to create and apply new migrations.
For services that don't have entities yet, skip migration creation but ensure the
MigrateAsync() call is in place for when entities are added.
```

---

### 2.10 Add HTTPS / TLS Configuration (SE-3)

**Gap refs:** SE-3 (High/Medium)

```
Devin prompt:
Configure HTTPS for development and document TLS termination for production. In each
service's Dockerfile, add `EXPOSE <port+1>` for the HTTPS port. Update
`ASPNETCORE_URLS` to `http://+:<port>;https://+:<port+1>`. Add development certificates
using `dotnet dev-certs https --trust` in a docker-compose setup script. For production,
add a note in README.md that TLS should be terminated at the Kubernetes ingress controller
or API gateway level. Configure the API Gateway to use HTTPS for downstream service
communication when running in production.
```

---

## Phase 3 — Polish (Lower Severity)

*Target: ongoing. Improves developer experience and operational maturity.*

### 3.1 Add OpenTelemetry Distributed Tracing (OB-4)

**Gap refs:** OB-4 (Medium/Medium)

```
Devin prompt:
Add OpenTelemetry distributed tracing to all services. Install
`OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Instrumentation.AspNetCore`,
`OpenTelemetry.Instrumentation.Http`, `OpenTelemetry.Instrumentation.EntityFrameworkCore`,
and `OpenTelemetry.Exporter.Otlp` in Shared.Infrastructure. Create an extension method
`AddSharedTracing(IServiceCollection, string serviceName)` that configures tracing with
ASP.NET Core, HttpClient, and EF Core instrumentation. Export traces to an OTLP endpoint
configured via environment variable. Add a Jaeger service to docker-compose.yml for local
trace visualization. Register tracing in all services' Program.cs.
```

---

### 3.2 Add Prometheus Metrics (OB-5)

**Gap refs:** OB-5 (Medium/Medium)

```
Devin prompt:
Add Prometheus metrics to all services. Install `OpenTelemetry.Exporter.Prometheus.AspNetCore`
in Shared.Infrastructure. Create an extension method `AddSharedMetrics(IServiceCollection,
string serviceName)` that configures metrics for ASP.NET Core request duration, HTTP client
calls, and custom business metrics. Map a `/metrics` endpoint in each service's Program.cs.
Add custom counters for: notifications created, notifications rendered, notifications failed.
Add a Prometheus + Grafana stack to docker-compose.yml for local monitoring.
```

---

### 3.3 Add Database and RabbitMQ Health Checks (OB-3)

**Gap refs:** OB-3 (Medium/Small)

```
Devin prompt:
Enhance health checks in all services. Install `AspNetCore.HealthChecks.NpgSql` and
`AspNetCore.HealthChecks.Rabbitmq` in each API project. In each Program.cs, add:
`builder.Services.AddHealthChecks().AddNpgSql(connectionString).AddRabbitMQ(rabbitConnectionString);`
Add separate liveness (`/healthz/live`) and readiness (`/healthz/ready`) endpoints.
The readiness probe should include DB and RabbitMQ checks. The liveness probe should be
a simple 200 OK. Update the Kubernetes Helm chart health-check paths accordingly (add a
note in README).
```

---

### 3.4 Add Pagination Metadata to List Endpoints (AD-2)

**Gap refs:** AD-2 (Medium/Small)

```
Devin prompt:
Update all paginated list endpoints to return pagination metadata. Create a shared
`PagedResult<T>` class in Shared.Contracts with properties: `Items (IReadOnlyList<T>)`,
`Page (int)`, `PageSize (int)`, `TotalCount (int)`, `TotalPages (int)`. Update
`INotificationRepository.GetAllAsync()` to return `PagedResult<OrderNotification>` and
include a count query. Update `NotificationController.GetAll()` to return the
`PagedResult`. Apply the same pattern to all other service list endpoints.
```

---

### 3.5 Standardize API Route Naming (AD-3)

**Gap refs:** AD-3 (Medium/Small)

```
Devin prompt:
Standardize all API controller routes to use plural resource names matching the gateway
routes. Update each controller's `[Route]` attribute:
- IdentityController: `[Route("api/identity")]` (keep singular for identity resource)
- CustomerController: `[Route("api/customers")]`
- OrderController: `[Route("api/orders")]`
- ProductController: `[Route("api/products")]`
- NotificationController: `[Route("api/notifications")]`
Update any `CreatedAtAction` or internal URL references to match the new routes.
```

---

### 3.6 Add Shared DI Extensions (CO-5)

**Gap refs:** CO-5 (Low/Small)

```
Devin prompt:
Create shared DI extension methods in Shared.Infrastructure to reduce boilerplate across
services. Create a class `ServiceCollectionExtensions` with:
- `AddSharedInfrastructure(IServiceCollection, IConfiguration)` that registers:
  CorrelationIdMiddleware, Serilog, health checks, OpenTelemetry, rate limiting.
- `AddSharedSwagger(IServiceCollection)` that configures Swashbuckle with API versioning
  and XML doc comments.
- `UseSharedMiddleware(WebApplication)` that adds middleware in the correct order:
  exception handling, correlation ID, authentication, authorization.
Update all services' Program.cs to use these extension methods instead of manual registration.
```

---

### 3.7 Add Response Envelope and OpenAPI Annotations (AD-5, AD-6)

**Gap refs:** AD-5 (Medium/Small), AD-6 (Low/Small)

```
Devin prompt:
Create a shared `ApiResponse<T>` wrapper in Shared.Contracts with properties:
`Data (T)`, `Success (bool)`, `Error (string?)`, `TraceId (string?)`. Update all
controller endpoints to return `ApiResponse<T>` instead of raw objects. Add
`[ProducesResponseType]` attributes to all controller methods specifying the response type
and possible HTTP status codes (200, 400, 401, 404, 500). Enable XML documentation
generation in all API .csproj files with `<GenerateDocumentationFile>true</GenerateDocumentationFile>`
and configure Swashbuckle to include XML comments.
```

---

### 3.8 Add Filtering and Sorting to List Endpoints (AD-4)

**Gap refs:** AD-4 (Low/Medium)

```
Devin prompt:
Add filtering and sorting query parameters to all list endpoints. For the Notification
service, add support for filtering by: `status` (enum), `type` (enum), `customerId` (Guid),
`dateFrom` and `dateTo` (DateTime). Add a `sortBy` parameter (createdAt, sentAt, orderTotal)
and `sortDirection` (asc, desc). Create a shared `QueryParameters` base class in
Shared.Contracts with `Page`, `PageSize`, `SortBy`, `SortDirection`. Extend it per service
with service-specific filter fields. Update repository methods to accept filter/sort parameters
and build dynamic LINQ queries using `IQueryable` extensions.
```

---

### 3.9 Add Contract Tests (TE-3)

**Gap refs:** TE-3 (High/Medium)

```
Devin prompt:
Add consumer-driven contract tests for the OrderPlacedEvent between the Order and
Notification services. Install `PactNet` in a new `tests/Contracts/` test project.
Create a consumer test in the Notification service perspective that defines the expected
shape of `OrderPlacedEvent`. Create a provider test in the Order service perspective that
verifies it produces events matching the consumer's expectations. Add a Pact Broker
service to docker-compose.yml for local development. Add contract test execution to the CI
pipeline. This ensures the Order → Notification event contract cannot drift silently.
```

---

### 3.10 Add Graceful Shutdown and Timeouts (RE-3, RE-7)

**Gap refs:** RE-3 (Medium/Small), RE-7 (Medium/Small)

```
Devin prompt:
Add graceful shutdown handling and timeout configuration to all services. In each
Program.cs, configure `WebApplicationBuilder` with:
`builder.WebHost.UseShutdownTimeout(TimeSpan.FromSeconds(30));`
Add `IHostApplicationLifetime` usage to log shutdown events and drain in-flight requests.
For database operations, configure command timeout in the DbContext options:
`options.UseNpgsql(connString, npgsql => npgsql.CommandTimeout(30));`
For any HttpClient registrations, add a default timeout of 10 seconds.
Add `SIGTERM` handling documentation to the README for Kubernetes deployments.
```

---

## Phase Summary

| Phase | Items | Focus | Estimated Effort |
|-------|-------|-------|-----------------|
| **Phase 1** | 10 items | Error handling, observability, security fundamentals | 1–2 sprints |
| **Phase 2** | 10 items | Core service implementation, auth, testing, CI, resilience | 2–4 sprints |
| **Phase 3** | 10 items | Tracing, metrics, API polish, contracts, DX improvements | Ongoing |
