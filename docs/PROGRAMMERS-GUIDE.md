# MicroserviceStarter — Programmer's Guide

> Part of a five-project .NET 10 starter suite: **MicroserviceStarter**, **RagStarter**, **BlockchainStarter**, **McpStarter**, **TunnelStarter**.
> This copy is self-contained (project chapter first, shared conventions after) so it travels with the repository.

**Path:** `D:\MicroserviceStarter` · **Type:** production-shaped service backend ·
**Ports:** Kestrel default (configure explicitly) · **Infra:** PostgreSQL, RabbitMQ, Redis

Use it when the problem is *service-to-service*: APIs, persistence, messaging,
deployment. Delete the sample `Products` slice and build your domain in its place.

---

## 1. Solution map

```
src/
  SharedKernel/     Result/Error, Entity + domain events, IDateTimeProvider
  Domain/           Products aggregate, ProductErrors, ProductCreatedDomainEvent
  Application/      Products/{Create,GetById,List,Delete}
                    Abstractions: IApplicationDbContext, ICacheService, IEventBus,
                                  IDomainEventsDispatcher, PagedList
                    Behaviors: ValidationDecorator, LoggingDecorator
                    Persistence: DomainEventsDbContext
                    Contracts: ProductCreatedIntegrationEvent
  Infrastructure/   Database (EF Core 10 + Npgsql, snake_case)
                    Caching (HybridCache + Redis)
                    Messaging (MassTransit 9 + RabbitMQ, ProductCreatedConsumer)
                    Outbox (OutboxMessage, OutboxEventBus, OutboxProcessorBackgroundService)
  Api/              versioned endpoints, JWT, health, OTel, Scalar, gRPC service
k8s/                Kustomize: namespace, configmap, secret, postgres, rabbitmq, redis, api + HPA
tests/              Architecture (4), Application.UnitTests (8), IntegrationTests (Testcontainers)
```

**Dependency flow:** `Api → Infrastructure → Application → Domain → SharedKernel`.

---

## 2. Trace one request end to end

`POST /api/v1/products` with a product payload:

1. `Api/Endpoints/Products/ProductEndpoints.cs` — the versioned group binds
   `CreateProductCommand` and resolves `ICommandHandler<CreateProductCommand, Guid>`.
2. `ValidationDecorator` runs `CreateProductCommandValidator`.
3. `CreateProductCommandHandler` checks the SKU is unique, creates the `Product`,
   raises `ProductCreatedDomainEvent`, adds it to `IApplicationDbContext`.
4. Because the context derives from `DomainEventsDbContext`, `SaveChangesAsync`
   dispatches domain events after saving.
5. The integration event is **staged in the outbox** (not published inline), then saved
   in the same transaction as the product.
6. `OutboxProcessorBackgroundService` (a hosted service, 2s poll) publishes
   `ProductCreatedIntegrationEvent` through MassTransit to RabbitMQ.
7. `ProductCreatedConsumer` receives it and logs.

That is the whole "no dual-write" story: **product + outbox commit together**.

### Reading paths

`GET /api/v1/products/{id}` goes through `GetProductByIdQueryHandler`, which uses
`ICacheService` (HybridCache: L1 memory, L2 Redis). `DELETE` is `RequireAuthorization()`.

---

## 3. Configuration

| Key | Default | Notes |
|---|---|---|
| `ConnectionStrings:Database` | `Host=localhost;Port=5432;...` | PostgreSQL |
| `ConnectionStrings:Redis` | `localhost:6379` | empty ⇒ memory-only cache |
| `Messaging:Transport` | `RabbitMQ` | set `InMemory` for tests / single-node dev |
| `Messaging:Host` / `Username` / `Password` | `localhost` / `guest` / `guest` | |
| `Jwt:Secret` / `Issuer` / `Audience` | dev placeholders | **move to secrets** |

There is **no `Urls` key and no `launchSettings.json`**, so Kestrel uses its default
binding. Be explicit:

```powershell
$env:ASPNETCORE_URLS='http://localhost:5080'
& 'D:\dotnet\dotnet.exe' run --project src/Api
```

---

## 4. Run

```powershell
cd D:\MicroserviceStarter
docker compose up -d                      # postgres :5432, rabbitmq :5672/:15672, redis :6379
$env:ASPNETCORE_URLS='http://localhost:5080'
& 'D:\dotnet\dotnet.exe' run --project src/Api
```

- Scalar UI: `http://localhost:5080/scalar/v1`
- Health: `http://localhost:5080/health`
- RabbitMQ UI: `http://localhost:15672`

Docker publish path uses port **8080** (`docker-compose.yml`).

### ⚠️ First-run requirement: migrations

This project has **no EF migration yet**. Nothing will create the schema.
Generate it before the first real run:

```powershell
& 'D:\dotnet\dotnet.exe' tool restore
& 'D:\dotnet\dotnet.exe' tool run dotnet-ef migrations add InitialCreate `
    --project src/Infrastructure --startup-project src/Api
& 'D:\dotnet\dotnet.exe' tool run dotnet-ef database update `
    --project src/Infrastructure --startup-project src/Api
```

(The integration tests do not need this — they use `EnsureCreated()` against a
Testcontainers PostgreSQL.)

---

## 5. Extending it

**Pattern for a new aggregate** — replace `Product` with your own:

| Step | File |
|---|---|
| 1 | `src/Domain/<Area>/<Entity>.cs` + `<Area>Errors.cs` |
| 2 | `src/Infrastructure/Database/<Entity>Configuration.cs` |
| 3 | `src/Application/<Area>/<UseCase>/…` (auto-registered) |
| 4 | `src/Api/Endpoints/<Area>/<Area>Endpoints.cs` + `.Map<Area>Endpoints()` |
| 5 | migration (above) |
| 6 | `tests/…/Application.UnitTests` + `IntegrationTests` |

**Add caching** — inject `ICacheService` into a query handler:

```csharp
Product? product = await cacheService.GetOrCreateAsync($"product:{id}",
    async ct => await context.Products.SingleOrDefaultAsync(p => p.Id == id, ct),
    TimeSpan.FromMinutes(5), cancellationToken);
```

**Publish an event** — call `IEventBus.PublishAsync(msg, ct)`. It stages into the outbox,
so **call it before `SaveChangesAsync`** (the current handler does exactly that).

**Add a gRPC method** — extend `Protos/products.proto`, implement the base in
`Api/Services/ProductGrpcService.cs`, `MapGrpcService` is already wired.

**Add a K8s secret** — edit `k8s/secret.yaml` locally only; use External Secrets /
Sealed Secrets / Vault in production.

---

## 6. Tests

```powershell
& 'D:\dotnet\dotnet.exe' test --filter "FullyQualifiedName!~IntegrationTests"   # 12 fast
& 'D:\dotnet\dotnet.exe' test --filter "FullyQualifiedName~IntegrationTests"    # needs Docker
```

- **Architecture (4):** each layer may not reference the ones above it.
- **Unit (8):** create handler (success + duplicate SKU), validator, `Result`.
- **Integration:** upload → create → get-by-id over real HTTP + Postgres container.

---

## 7. Known limits / next steps

1. **No migration** — the single biggest gap; generate it as shown in §4.
2. **Outbox is at-least-once, naïve polling.** No per-message retry/backoff, no
   poison-message quarantine, no "processing" lease. Duplicates are possible if the
   process dies between publish and marking processed. Harden it (retry + dead-letter,
   or MassTransit's built-in EF outbox) before relying on exactly-once-ish semantics.
3. **No identity feature.** JWT validation is wired; token issuance/user store is yours.
4. **Secrets are placeholders** (`Jwt:Secret`, DB password).
5. **MassTransit 9 / Asp.Versioning 10 are very new.** If your team prefers stability,
   pin older majors and expect API differences.

---

## 8. The shared architecture

All four use the same five layers and the same dependency rule:

```
Web / Api  →  Infrastructure  →  Application  →  Domain  →  SharedKernel
```

Dependencies **only** point inward. This is not a suggestion: each project has an
architecture test that fails the build if someone violates it.

### What lives where

| Layer | Contains | Must NOT contain |
|---|---|---|
| `SharedKernel` | `Result`, `Error`, `ValidationError`, `Entity`, `IDateTimeProvider` | anything else |
| `Domain` | entities, value objects, domain errors, pure algorithms, domain events | EF Core, HTTP, DI, logging |
| `Application` | use cases (vertical slices), abstractions (`I*`), validators, decorators | EF Core queries against provider types, HTTP, SDKs |
| `Infrastructure` | EF Core `DbContext`, external clients, provider SDKs, background services | business rules |
| `Api` / `Web` | endpoints, DI wiring, middleware, UI | business rules |

### The `Result` pattern (read this first)

No exceptions for expected failures. Every use case returns `Result` or `Result<T>`:

```csharp
Result<Product> result = await handler.Handle(command, cancellationToken);

if (result.IsFailure)
{
    // result.Error.Code / .Description / .Type
}

var product = result.Value; // throws if the result is a failure
```

`Error.Type` maps directly to HTTP in `CustomResults.Problem`:

| `ErrorType` | HTTP |
|---|---|
| `Validation`, `Problem` | 400 |
| `NotFound` | 404 |
| `Conflict` | 409 |
| `Failure` | 500 |

`ValidationError` additionally serialises to a problem-details `errors` array.

### Vertical slices, not layers-in-folders

Every use case is one folder:

```
Application/Products/Create/
    CreateProductCommand.cs          ← the request (record)
    CreateProductCommandHandler.cs   ← the logic
    CreateProductCommandValidator.cs ← FluentValidation rules
```

Handlers are **auto-registered by Scrutor** — you never edit `DependencyInjection.cs`
when adding a use case. Every handler is wrapped, in order, with:

1. `ValidationDecorator` — runs validators, short-circuits into a `ValidationError`
2. `LoggingDecorator` — logs start/finish and failures

Registrations use `TryDecorate` (not `Decorate`) so an interface with **zero**
implementations does not crash startup at design time.

---

## 9. Shared conventions

| Topic | Convention |
|---|---|
| Use case naming | `<Verb><Noun>Command` / `<Verb><Noun>Query` |
| Handler visibility | `internal sealed class` + `InternalsVisibleTo` the test projects |
| Validation | FluentValidation in a separate `Validator` class, never in the handler |
| Errors | static `XxxErrors` class returning `Error.Xxx(...)` with a stable code like `Products.NotFound` |
| Time | inject `IDateTimeProvider`, never call `DateTime.UtcNow` directly |
| Endpoints | one `MapXxxEndpoints` static class per area, called from `Program.cs` |
| HTTP errors | `result.Match(Results.Ok, CustomResults.Problem)` — never hand-roll responses |
| Tests | one folder per concern: `UnitTests`, `ArchitectureTests`, `IntegrationTests` |

---

## 10. Toolchain: build it correctly

The machine has **.NET SDK 8.0.203 on `PATH`**, which cannot target `net10.0`.
The working SDK is installed at `D:\dotnet` (10.0.403).

Set these for every shell session:

```powershell
$env:DOTNET_ROOT='D:\dotnet'
$env:DOTNET_CLI_HOME='D:\dotnet-cli-home'
$env:NUGET_PACKAGES='D:\nuget-packages'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1'
$env:TMP='D:\dotnet-tmp'; $env:TEMP='D:\dotnet-tmp'
```

Then always invoke the explicit binary:

```powershell
& 'D:\dotnet\dotnet.exe' build <project>.slnx
& 'D:\dotnet\dotnet.exe' test <project>.slnx
& 'D:\dotnet\dotnet.exe' run --project src/Api
```

**EF Core tooling:** the globally installed `dotnet-ef` is **7.0.5** and cannot touch
EF Core 10 projects. RagStarter and BlockchainStarter ship a local manifest
(`dotnet-tools.json`) pinning `dotnet-ef` 10.0.9:

```powershell
& 'D:\dotnet\dotnet.exe' tool restore
& 'D:\dotnet\dotnet.exe' tool run dotnet-ef migrations add <Name> `
    --project src/Infrastructure --startup-project src/Api --output-dir Database/Migrations
```

**Packages:** all four use Central Package Management (`Directory.Packages.props`).
Add a version there once, then reference it by name only. Never put a version in a
`.csproj`.

---

## 11. Recipe: add a new feature (works in all four)

1. **Domain** — add the entity + a `XxxErrors` class (+ a domain event if other code cares).
2. **Infrastructure** — add `IEntityTypeConfiguration<T>` in `Database/Configurations`
   (or `Database/XxxConfiguration.cs` in MicroserviceStarter).
3. **Application** — create `Application/<Area>/<UseCase>/` with request, handler and
   validator. No DI edits: Scrutor finds it.
4. **Api** — add the endpoint to `Endpoints/<Area>Endpoints.cs` and confirm
   `Map<Area>Endpoints()` is called in `Program.cs`.
5. **Migration** — `dotnet-ef migrations add <Name>` (see above). RagStarter and
   BlockchainStarter apply migrations on startup.
6. **Tests** — unit test for the handler + validator, integration test for the HTTP
   round-trip. The architecture tests need no changes and will catch layering mistakes.
7. **Docs** — update `requests.http` and the project `README.md`.

> Rule of thumb: if you find yourself editing `DependencyInjection.cs` for a normal
> use case, something is off — only new *infrastructure* belongs there.

---

## 12. Gotchas we already hit (save yourself the debugging)

| # | Symptom | Cause / fix |
|---|---|---|
| 1 | `NETSDK1045: does not support net10.0` | You used the system `dotnet` 8.0.203. Use `D:\dotnet\dotnet.exe`. |
| 2 | `NU1605: detected package downgrade` | A transitive package needs a newer `Microsoft.Extensions.*`. Bump the pin in `Directory.Packages.props`. |
| 3 | `Could not find registered services for ICommandHandler<TCommand>` at `dotnet ef` time | Scrutor `Decorate` throws when an interface has zero implementations. Use `TryDecorate`. |
| 4 | Integration tests silently use the wrong provider/connection | Config read at registration time is too early for `WebApplicationFactory`. Read config **inside** the factory lambda. |
| 5 | Hashes change after saving to SQLite | SQLite returns `DateTimeKind.Unspecified`; `"O"` format then drops the `Z`. Normalize with `DateTime.SpecifyKind(x, DateTimeKind.Utc)`. |
| 6 | `Block #0 Hash or Proof-of-Work is invalid` after reload | Same as #5, or transaction order lost. Persist an explicit `PositionInBlock` and sort by it. |
| 7 | SSE test fails on a phrase that is clearly present | Tokens stream separately; parse the `data:` frames and concatenate `Delta` texts. |
| 8 | `HybridCache` throws when a cached factory returns `null` | It does not cache nulls. Catch `InvalidOperationException` and return `default`. |
| 9 | Health check for RabbitMQ won't compile | `AspNetCore.HealthChecks.Rabbitmq` 9.x takes a connection factory, and RabbitMQ.Client 7 is async (`CreateConnectionAsync`). |
| 10 | `AddRabbitMQ`/versioning build errors | MassTransit 9 and `Asp.Versioning` 10 changed APIs (`Asp.Versioning.Builder`). Copy the working calls from the project. |

---

