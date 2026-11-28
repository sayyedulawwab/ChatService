# ChatService — Codebase & Conventions Guide

Real-time chat backend: REST API plus a SignalR hub. This file and the per-project `CLAUDE.md` files are the source of truth for architecture, naming and testing conventions.

**New code must match existing patterns exactly. Do not introduce new abstractions or libraries.** In particular:

- **No MediatR.** CQRS dispatch uses the custom `ICommandHandler` / `IQueryHandler` interfaces plus Scrutor decorators.
- **No AutoMapper or mapper classes, no generic CRUD repositories, no `IUnitOfWork`.** Handlers use `IApplicationDbContext`; every endpoint has its own command or query and handler.

| Guide | Covers |
|---|---|
| [src/ChatService.Domain/CLAUDE.md](src/ChatService.Domain/CLAUDE.md) | Entities, value objects, strongly typed ids, errors |
| [src/ChatService.Application/CLAUDE.md](src/ChatService.Application/CLAUDE.md) | Commands and queries, handlers, validators, responses, auth use cases |
| [src/ChatService.Infrastructure/CLAUDE.md](src/ChatService.Infrastructure/CLAUDE.md) | EF Core, MongoDB mapping, migrations, auth, DI |
| [src/ChatService.API/CLAUDE.md](src/ChatService.API/CLAUDE.md) | Controllers, ProblemDetails, versioning, the auth cookies and CSRF header, the hub, OpenAPI |
| [tests/ChatService.IntegrationTests/CLAUDE.md](tests/ChatService.IntegrationTests/CLAUDE.md) | HTTP and hub tests (Testcontainers + Respawn) |

## Commands

```bash
dotnet build ChatService.slnx                    # must finish with 0 warnings: warnings are errors

dotnet test --project tests/ChatService.Domain.UnitTests
dotnet test --project tests/ChatService.Application.UnitTests   # validators
dotnet test --project tests/ChatService.ArchitectureTests
dotnet test --project tests/ChatService.IntegrationTests        # Docker must be running

cp .env.example .env && docker compose up -d     # PostgreSQL :5433, MongoDB :27017
dotnet user-secrets set "Jwt:SecretKey" "$(openssl rand -base64 48)" --project src/ChatService.API
dotnet run --project src/ChatService.API         # http://localhost:5223, Swagger UI at /swagger

# EF Core migrations (PostgreSQL only; Mongo has no migrations). dotnet-ef is pinned in dotnet-tools.json.
dotnet tool restore
dotnet ef migrations add <Name> --project src/ChatService.Infrastructure --startup-project src/ChatService.API
```

- In Development, startup runs `PrepareDevelopmentDatabaseAsync()`: it migrates, then seeds sample accounts and rooms only if `users` is empty (`DataSeeder`, password `test1234`).
- **`Jwt:SecretKey` is in no committed file**, and the host refuses to start without one of at least 32 bytes. Use user-secrets locally, `Jwt__SecretKey` elsewhere.
- Every build regenerates `src/ChatService.API/ChatService.API.json` (OpenAPI). ChatClient generates its types from it; commit it with API changes.
- CI ([.github/workflows/ci.yml](.github/workflows/ci.yml)) builds in Release and runs all four test projects.

## Stack and build

- .NET 10 (`net10.0` in `Directory.Build.props`), ASP.NET Core controllers, SignalR
- PostgreSQL 18 through EF Core 10 (snake_case); MongoDB 9 through the official driver
- Central package versions in `Directory.Packages.props` (exact pins); `AnalysisMode=All`, `TreatWarningsAsErrors`, SonarAnalyzer, `.editorconfig` mostly at `:error`. Folder-specific rule exceptions are at the end of `.editorconfig`, each with a reason.

## Architecture

```
API → Application → Domain
API → Infrastructure                     (DI wiring, dev migrate and seed)
Infrastructure → Application → Domain    (implements the Application ports)
```

- **Domain** references nothing: no EF, no MongoDB, no attributes.
- **Application** defines the ports: `IApplicationDbContext` (EF `DbSet`s for `User`, `RefreshToken`, `Room`), `IConversationRepository` and `IMessageRepository` (MongoDB), `IUserQueryRepository` (provider SQL), `IAuthService`, `IJwtService`. Time comes from .NET's `TimeProvider`. It references EF Core for `DbSet` and LINQ, but not Npgsql or MongoDB (architecture tests check both).
- **Infrastructure** implements them. **API** maps HTTP and hub calls to commands and queries.

### Two data stores, split by entity

| Store | Entities | Access |
|---|---|---|
| PostgreSQL (`ApplicationDbContext`) | `User`, `RefreshToken`, `Room` → `Member` | Handlers use `IApplicationDbContext` directly |
| MongoDB (`MongoDbContext`, singleton) | `Conversation`, `Message` | `IConversationRepository`, `IMessageRepository`; every write is stored at once (no unit of work) |

`CreateRoom` saves the room to PostgreSQL, then inserts its conversation into Mongo (`TryAddRoomConversationAsync`; the partial unique index `ux_room_conversation` makes it idempotent, and a Mongo failure is logged, not returned). The two writes are not atomic: if the Mongo insert fails, the first `SendRoomMessage` creates the conversation. A direct conversation is created on the first `SendDirectMessage`; `Conversation.DirectKey` (`"{low id}:{high id}"`) has the partial unique index `ux_direct_conversation`, so two first messages at once share one conversation.

`ApplicationDbContext.SaveChangesAsync` turns `DbUpdateConcurrencyException` into `ConcurrencyException` and PostgreSQL unique violations into `UniqueConstraintException`. Handlers that can lose a race (register, join, invite join, leave) catch them and return the matching `Result`; anything else becomes a 409 or 500 ProblemDetails in `ExceptionHandler`.

## Request lifecycle

1. A controller action (or a hub method) builds a command or query from the route, body and the user id from the token, and calls the handler injected as an action parameter (the hub resolves it from `IServiceProvider`).
2. Decorators run **`LoggingHandlers` (outer) → `ValidatingHandlers` → handler**, for commands and queries alike. A validator failure returns a 400 `ValidationError` without calling the handler.
3. The handler loads aggregates, builds value objects, changes state only through domain methods, saves once and returns `Result<T>`.
4. A failure becomes `result.Error.ToActionResult()` (ProblemDetails) in a controller, or a `HubException` with `error.ToHubMessage()` in the hub.

Membership is checked in Application (`RoomAccess`, `SendRoomMessage`), so REST and the hub enforce the same rule.

## Naming

| Artifact | Pattern | Example |
|---|---|---|
| Commands / queries | `{Verb}{Entity}Command`, `Get…Query`, `Search…Query` | `JoinRoomCommand`, `GetRoomMessagesQuery` |
| Handlers / validators | `{Request}Handler`, `{Request}Validator` | `JoinRoomCommandHandler` |
| Feature folder | `Application/{Module}/{Operation}/` | `Application/Rooms/JoinRoom/` |
| Responses | `{Entity}Response` (`public sealed class`) | `RoomSummaryResponse` |
| Request DTOs | `{Verb}{Entity}Request` (`record`) next to the controller | `CreateRoomRequest` |
| Controllers | `{Resource}Controller` in `API/Controllers/{Resource}/` | `RoomsController` |
| Ids | `{Entity}Id(Guid Value)` | `RoomId` |
| Errors | `{Entity}Errors`, codes `"{Entity}.{Reason}"` | `RoomErrors.NotMember` |
| Tables / columns | snake_case (automatic) | `refresh_tokens.revoked_on_utc` |
| Timestamps | `CreatedOnUtc`, `UpdatedOnUtc`, `JoinedOnUtc` (`DateTime`, UTC) | |

## Code style (enforced at build)

- File-scoped namespaces; `using` directives outside the namespace, `System.*` first; always braces.
- Explicit types; `var` only when the type is apparent from the right-hand side (`new X(...)`, `X.Create(...)`, `UserId.New()`).
- Primary constructors for DI in handlers, repositories, services, controllers and the hub.
- Handlers, repositories and EF configurations are `internal sealed`. Entities are `public sealed`. Validators are `public class`. Responses are `public sealed class` with `required` reference properties.
- Structured logging only (source-generated `[LoggerMessage]` or templates), never interpolation in log calls.
- Expected business failures return `Result.Failure`; throw only for bugs and infrastructure failures.

## Known quirks

- Presence (`PresenceTracker`) is in memory: correct for one instance only.
- Emails are trimmed and stored lowercase, so the unique index catches case-only duplicates.
- Auth matches EcommerceApp: both tokens in HttpOnly cookies, `X-CSRF: 1` on every write. The refresh handler revokes the old token and inserts the new one in two statements; if the insert fails the user signs in again (fails safe, as in EcommerceApp).
- Login reports a missing user and a wrong password with the same `UserErrors.InvalidCredentials` (401). Keep it that way. There is no password-change endpoint; when one is added it must revoke all of the user's refresh tokens.
- A room whose last member or admin leaves is kept, with no owner.
