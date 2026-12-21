# OnlyShrooms backend — app shape

Shared conventions for humans and agents (any IDE). Use this as a map to the current backend, not as permission to expand its architecture. Follow existing patterns where they fit; call out intentional deviations and update this document when a change establishes a new shared convention.

**Canonical sources**

| Concern | File |
|---------|------|
| Application startup / middleware / auth | `OS.WebApi/Program.cs` |
| HTTP endpoints | `OS.WebApi/Controllers/` |
| SignalR chat | `OS.WebApi/Hubs/ChatHub.cs` |
| Public API contracts | `OS.WebApiDto/` |
| HTTP ↔ model mapping | `OS.WebApi/Mapping/` |
| Business rules | `OS.Services/` |
| Service and repository contracts | `OS.Interfaces/` |
| Persistence / EF Core | `OS.Repository/` |
| Database entities / enum values | `OS.Entities/` |
| Service-facing models | `OS.Model/` |
| Service unit tests | `OS.Services.Tests/` |
| Repository tests | `OS.Repository.Tests/` |
| API / SignalR integration tests | `OS.WebApi.IntegrationTests/` |

Solution: `src/backend/OnlyShrooms/OnlyShrooms.slnx`. Target framework: .NET 10; nullable reference types and implicit usings are enabled in `Directory.Build.props`.

---

## Stack & project boundaries

| Project | Responsibility |
|---------|----------------|
| `OS.WebApi` | ASP.NET Core host, controllers, middleware, auth, SignalR hub, API mapping |
| `OS.WebApiDto` | Request / response wire contracts and API enum types |
| `OS.Services` | Business logic, normalization, validation, security helpers |
| `OS.Interfaces` | Service and repository interfaces |
| `OS.Model` | Service-facing domain models, enums, shared domain exceptions |
| `OS.Repository` | EF Core `DbContext`, configurations, migrations, repositories, persistence mapping |
| `OS.Entities` | EF Core persistence entity types and persistence enums |

Keep the dependency direction: Web API → Services / Repository / Interfaces / Model / DTOs; Services → Interfaces / Model; Repository → Interfaces / Model / Entities. Do not make domain models depend on ASP.NET, DTO, or EF Core types. Controllers should not query `DbContext` or repositories directly.

Typical request flow:

```text
HTTP request → controller → DTO mapper → service interface → service
             → repository interface → EF Core repository → SQLite
HTTP response ← response mapper ← service model ← repository
```

Services and repositories are registered as scoped dependencies through `AddOsServices()` and `AddOsRepository(...)`. Add new implementations to those existing registration methods.

---

## HTTP API conventions

- Controllers live in `OS.WebApi/Controllers`, use `[ApiController]`, a plural resource route such as `[Route("api/grzybobrania")]`, and constructor-injected service interfaces.
- Actions are async, accept and forward a `CancellationToken`, and return `ActionResult<T>` or an appropriate `IActionResult`.
- Keep HTTP concerns in controllers: map request DTOs to models, invoke the service, map models to response DTOs, and choose HTTP status codes. Use `CreatedAtRoute` for create actions when a named GET route exists; return `NotFound()` when a service/repository returns `null`.
- Public request and response types belong in `OS.WebApiDto`; use data annotations for request-shape validation. Keep wire enum names stable: JSON serializes enums as strings, with current enum member names (for example `PLANOWANE` and `W_TOKU`).
- Keep API mapping in `OS.WebApi/Mapping` (Mapperly is already used). Persistence mapping belongs separately in `OS.Repository/Mapping`.
- `ValidationFailedException` represents a business/input validation failure. The registered exception handler writes it as HTTP 400 Problem Details. Missing resources normally use 404, not this exception.
- Every request gets an 8-character hex `eventId`. Responses include `X-Event-Id`; Problem Details also include `eventId`. Unexpected 500 bodies stay generic and must not include exception text.
- File logs live under `Logging:Directory` as `YYYY/MM/DD/front.log`, `back.log`, and `database.log`. File sinks keep Warning+ for 30 days. Database categories go to `database.log`; other backend events go to `back.log`.
- Do not add broad catches or convert unexpected failures into success-shaped responses. Add endpoint behavior to integration tests.

### Current routes and auth

| Controller | Route | Current behavior |
|------------|-------|------------------|
| `GrzybobranieController` | `/api/grzybobrania` | List, get by ID, create, update |
| `ZadanieController` | `/api/zadania` | List, get by ID, create, update |
| `GrzybiarzController` | `/api/grzybiarze` | `[Authorize]` on controller; list, current user, get by ID |
| `ChatController` | `/api/chat/rooms/{roomId}/messages` | Chat history |
| `AuthController` | `/api/auth` | Login, registration, Google callback, and email confirmation/reset flows; actions are explicitly `[AllowAnonymous]` |
| `FrontendLogsController` | `/api/logs/frontend` | Anonymous, rate-limited ingest of frontend Warning+ events into `front.log` |
| `AdminLogsController` | `/api/admin/logs` | Admin-only list/view/download of daily `front` / `back` / `database` logs |

`Program.cs` configures JWT bearer authentication, Google OAuth, and authorization middleware. Authorization is **not globally required** by the host; current authorization attributes are endpoint-specific. Check the target controller and intended product behavior before adding/changing authorization—do not assume all current routes require authentication. The chat hub at `/hubs/chat` uses SignalR and currently derives sender identity from connection query parameters; its source explicitly marks that identity as temporary and not security-trusted. Do not copy that identity mechanism for new authenticated features.

Auth email and login actions use named rate-limit policies in `Program.cs`. Preserve the policy and anonymous-access intent when changing those endpoints.

---

## Business logic & validation

- Add or change behavior in the matching `OS.Services` implementation and expose it through `OS.Interfaces/Services`; keep controllers thin.
- Services depend on repository/service interfaces, not EF Core or concrete repository classes.
- Normalize and validate input in the service before persistence (for example, trim text, reject blank required values, validate date ordering, and verify referenced records). Use `ValidationFailedException` for expected domain/input failures.
- Keep cancellation flowing through async service, repository, EF Core, and email operations.
- Service-facing types and enums live in `OS.Model`; persistence types live in `OS.Entities`; API types live in `OS.WebApiDto`. Map deliberately at each boundary rather than sharing entities or DTOs across layers.
- Use existing security helpers under `OS.Services/Security` for password/token operations; do not store raw passwords or email-link tokens.

---

## Persistence

- `OsDbContext` and entity configurations live in `OS.Repository`; configurations are discovered with `ApplyConfigurationsFromAssembly`.
- Repositories are internal implementations of interfaces from `OS.Interfaces/Repositories`. Keep query and save operations there; use `AsNoTracking()` for read-only EF queries and pass cancellation tokens to EF async calls.
- Keep mapping between `OS.Entities` and `OS.Model` in `OS.Repository/Mapping`.
- Schema changes require an EF Core migration and an updated model snapshot. Do not edit generated migration designer files by hand. The app applies migrations at startup via `MigrateOsDatabaseAsync()`.
- SQLite is configured in `AddOsRepository`. Preserve existing SQLite-specific behavior, including the UTC conversion for persisted timestamps where applicable.
- Register each new repository in `OS.Repository/DependencyInjection/ServiceCollectionExtensions.cs`; do not introduce a second context or bypass the repository interface without a concrete reason.

---

## Real-time chat

- HTTP history is handled by `ChatController`; realtime join/leave/send is handled by `ChatHub`; shared chat rules and persistence go through `IChatService`.
- Reuse `ChatRooms` normalization and limits. Keep room IDs and message validation in the service/model boundary, not duplicated in transport code.
- The hub maps validation failures to `HubException` because it is a SignalR transport; HTTP uses the registered Problem Details exception handler.
- Extend `ChatHubTests` and/or `ChatApiTests` for transport behavior, plus service/repository tests when changing underlying behavior.

---

## Testing

Run commands from `src/backend/OnlyShrooms`:

```sh
dotnet test OnlyShrooms.slnx
```

Add focused coverage at the layer that owns the behavior:

- `OS.Services.Tests`: normalization, validation, business rules; use the existing fake repositories.
- `OS.Repository.Tests`: EF mapping and persistence behavior.
- `OS.WebApi.IntegrationTests`: routes, status codes, JSON contracts, auth, middleware, and SignalR. `ApiFactory` provides an isolated SQLite database and test email sender; authenticated clients use the test auth scheme.

For a narrow change, run the affected test project first (for example `dotnet test OS.Services.Tests/OS.Services.Tests.csproj`), then run the solution suite when practical.

---

## Checklist for backend work

1. Find the closest existing controller/service/repository and follow its pattern where applicable.
2. Keep changes in the layer that owns the concern; update interfaces, dependency injection, and mappers consistently.
3. Keep DTO, model, and entity changes aligned without leaking one layer's types into another.
4. Preserve route, status-code, serialization, auth, and cancellation behavior unless the task explicitly changes it.
5. Add or update focused tests at the service, repository, or API boundary that verifies the behavior.
6. If persistence shape changes, add a migration and update the snapshot.
7. Update this document when the change intentionally establishes a new backend-wide convention.
