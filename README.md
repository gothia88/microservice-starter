# Microservice Starter (.NET 10)

A production-oriented **microservice starter** for .NET 10 — Clean Architecture with
vertical slices, plus everything a team typically needs to stand up a new service.

## Stack

| Concern | Choice |
|---|---|
| API | ASP.NET Core **10** minimal APIs |
| Architecture | Clean Architecture + **vertical-slice CQRS** (no MediatR) |
| Errors | `Result` / `Result<T>` + typed `Error` → RFC `ProblemDetails` |
| Data | **EF Core 10 + PostgreSQL**, snake_case, migrations-ready |
| Messaging | **MassTransit 9 + RabbitMQ** (also supports in-memory transport) |
| Caching | **HybridCache** (L1 memory + L2 Redis via `IDistributedCache`) |
| Auth | JWT bearer (wired, ready for your identity provider) |
| Validation | FluentValidation (decorator) |
| Versioning | `Asp.Versioning.Http` (URL segment) |
| Resilience | Polly via `Microsoft.Extensions.Http.Resilience` |
| Observability | Serilog + OpenTelemetry (traces/metrics) + health checks (Postgres/RabbitMQ) |
| API docs | OpenAPI + Scalar |
| Tests | xUnit + Shouldly + NSubstitute + Bogus + NetArchTest + Testcontainers |
| CI/CD | GitHub Actions + multi-stage Dockerfile + docker-compose |

## Solution layout

```
src/
  SharedKernel/       Result/Error, Entity, domain-event contracts, IDateTimeProvider
  Domain/             Products aggregate (sample), domain events, errors
  Application/        use cases (vertical slices), abstractions (IApplicationDbContext,
                      ICacheService, IEventBus), decorators, domain-event dispatcher
  Infrastructure/     EF Core DbContext, HybridCache, MassTransit bus, resilience
  Api/                host: endpoints, DI, versioning, auth, health, observability
tests/
  ArchitectureTests/      NetArchTest layer-boundary enforcement
  Application.UnitTests/   handler + validator unit tests (EF InMemory + NSubstitute)
  IntegrationTests/        WebApplicationFactory + Testcontainers (PostgreSQL)
```

Dependencies point inward: `Api → Infrastructure → Application → Domain → SharedKernel`.

## Run

Requires the **.NET 10 SDK**.

```bash
# infra (PostgreSQL + RabbitMQ + Redis)
docker compose up -d

# app
dotnet run --project src/Api
```

Then open the Scalar UI (Development): `http://localhost:8080/scalar/v1`.

### Endpoints (sample "Products" domain)

```
POST   /api/v1/products              create product (publishes ProductCreatedIntegrationEvent)
GET    /api/v1/products?search=&page=&pageSize=   list products (paged)
GET    /api/v1/products/{id}         get by id (cached)
DELETE /api/v1/products/{id}         delete (requires authorization)
GET    /health                       liveness + Postgres/RabbitMQ checks
```

See `requests.http` for ready-to-run examples.

## Tests

```bash
dotnet test                              # unit + architecture (integration needs Docker)
dotnet test --filter "FullyQualifiedName~IntegrationTests"   # needs Docker
```

## Configuration

| Key | Purpose |
|---|---|
| `ConnectionStrings:Database` | PostgreSQL connection string |
| `ConnectionStrings:Redis` | Redis connection string (empty = in-memory cache only) |
| `Messaging:Transport` | `RabbitMQ` (default) or `InMemory` |
| `Messaging:Host` / `Username` / `Password` | RabbitMQ connection |
| `Jwt:*` | JWT bearer settings |

## Adding a new feature

1. Add the entity to `Domain`.
2. Add a vertical slice in `Application/<Feature>/` (command/query + handler + validator).
3. Register the endpoint in `Api/Endpoints/` (mapped from `Program.cs`).
4. EF configuration in `Infrastructure/Database`.

Handlers and validators are auto-registered by Scrutor and wrapped with validation +
logging decorators; architecture tests will fail if layer boundaries are violated.

## Deploy to Kubernetes

Kustomize manifests live in `k8s/` (namespace, ConfigMap/Secret, PostgreSQL,
RabbitMQ, Redis, the API Deployment + Service + HPA).

```bash
kubectl apply -k k8s/            # deploy the whole stack
kubectl -n starter get pods      # verify
```

The API runs with `replicas: 2` and autoscales on CPU (HPA, 2–10). It serves REST,
gRPC, and `/health` on container port 8080. Replace the image in `k8s/api.yaml`
with your registry image, and set real secrets (never commit `k8s/secret.yaml`
values — use a secret manager in production).

## Extras demonstrated

- **Transactional outbox** — integration events are staged in an `OutboxMessage`
  table (same EF transaction as the business change) and published by
  `OutboxProcessorBackgroundService` with at-least-once delivery.
- **MassTransit consumer** — `ProductCreatedConsumer` shows the receive side
  (in a real system this lives in another service).
- **gRPC** — `ProductService.GetProduct` at `http://localhost:8080` (via
  `Grpc.AspNetCore` + `Protos/products.proto`).

## Notes

- `Jwt:Secret` in `appsettings.json` is a development placeholder — move it to
  user-secrets / a secret store in production.
- EF migrations are not generated yet; generate them with
  `dotnet ef migrations add Initial --project src/Infrastructure --startup-project src/Api`.
- The sample `Products` domain is a placeholder — rename/replace it for your service.
