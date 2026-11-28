# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

Solution `ChatService.slnx`: four projects under `src/`, tests under `tests/`. Package versions are central in `Directory.Packages.props`; project files have versionless `PackageReference`s. `Directory.Build.props` sets `net10.0`, nullable, `AnalysisMode=All` and `TreatWarningsAsErrors`, and SonarAnalyzer is a global package, so the build must finish with 0 warnings. Style rules come from `.editorconfig` (most at `:error`); rules switched off for one folder are at its end, each with a reason.

```bash
dotnet build ChatService.slnx                    # 0 warnings required
dotnet test --project tests/ChatService.Domain.UnitTests
dotnet test --project tests/ChatService.Application.UnitTests   # validators (internal, via InternalsVisibleTo)
dotnet test --project tests/ChatService.ArchitectureTests

cp .env.example .env && docker compose up -d     # PostgreSQL :5433, MongoDB :27017, Redis :6380
dotnet run --project src/ChatService.API         # http://localhost:5223, Swagger at /swagger

# EF Core migrations (PostgreSQL only; Mongo has no migrations). dotnet-ef is pinned in dotnet-tools.json.
dotnet tool restore
dotnet ef migrations add <Name> --project src/ChatService.Infrastructure --startup-project src/ChatService.API
```

In the Development environment, pending EF migrations are applied automatically at startup (`ApplyMigrations()` in [Program.cs](src/ChatService.API/Program.cs)). Connection strings and the `Jwt` section (issuer, audience, secret key) live in [appsettings.Development.json](src/ChatService.API/appsettings.Development.json) and match `compose.yml`; any other environment supplies them as environment variables (`ConnectionStrings__Database`, `ConnectionStrings__Redis`, `MongoDatabaseOptions__ConnectionString`, `Jwt__SecretKey`). CI ([.github/workflows/ci.yml](.github/workflows/ci.yml)) builds in Release and runs the three test projects.

## Architecture

Clean Architecture with CQRS. Project references run API → Application → Domain, API → Infrastructure, Infrastructure → Application. Domain references no packages: MongoDB mapping is done with `BsonClassMap` in `MongoDbContext`, not attributes. `tests/ChatService.ArchitectureTests` enforces the rest (controllers don't use Infrastructure; Domain doesn't reference MongoDB or EF Core).

- `ChatService.Domain`: entities, repository interfaces, the `Result`/`Error` types, and per-aggregate `*Errors` classes.
- `ChatService.Application`: commands and queries (no MediatR), one folder per use case (e.g. `Rooms/JoinRoom/`). `Abstractions/` holds interfaces Infrastructure implements. `AddApplication()` is in its `DependencyInjection.cs`.
- `ChatService.Infrastructure`: EF Core (PostgreSQL), MongoDB, Redis, JWT, password hashing, `Migrations/`. `AddInfrastructure(configuration)` is in its `DependencyInjection.cs`.
- `ChatService.API`: controllers, the hub, error mapping, `Program.cs` (also `AddSignalR`, CORS, Swagger).

### Three data stores, split by entity

| Store | Entities | Access |
|---|---|---|
| PostgreSQL (EF Core, `EfDbContext`, snake_case names) | `User`, `Room`, `Member` | Repositories plus `IUnitOfWork` (which is `EfDbContext`). Mapping is in `Infrastructure/EntityConfigurations/`. |
| MongoDB (`MongoDbContext`, singleton) | `Conversation`, `Message` | Repositories write directly, with no unit of work. Class maps are registered in the `MongoDbContext` static constructor; indexes are created in its constructor. |
| Redis (`ICacheRepository` over `IDistributedCache`) | nothing at the moment | Registered and required at startup, but no feature uses it since the room message list was dropped. |

SQL entities use `long` ids. Mongo entities use string ObjectIds. A group `Conversation` links to a room through `RoomId` and must have an empty `Participants` list. A direct conversation has a null `RoomId` and exactly two different participants, stored sorted so the pair identifies it (`GetDirect` matches the exact array). `Conversation.Create` enforces both rules by throwing `ArgumentException`; use `CreateForRoom`/`CreateDirect`. A room is private when `PasswordHash` is non-null, and every room has a unique `InviteCode`; joining by invite skips the password.

`CreateRoom` saves the room to PostgreSQL, then inserts its conversation into Mongo with `TryAddRoomConversation` (the partial unique index `ux_room_conversation` makes it idempotent; a Mongo failure is logged, not returned). The two writes are not atomic: if the Mongo insert fails, `SendRoomMessage` creates the conversation on the first message. A direct conversation is created on the first `SendDirectMessage` through `AddDirectConversationIfMissing`; `Conversation.DirectKey` ("{low}:{high}") has the partial unique index `ux_direct_conversation`, so two first messages at once share one conversation. `Member` rows cascade-delete with their room, which is what makes `Room.RemoveMember` (leave) delete the row.

`EfDbContext.SaveChangesAsync` turns `DbUpdateConcurrencyException` and PostgreSQL unique violations into the Application `ConcurrencyException`; handlers that can lose a race (join, invite join, leave) catch it and return the matching `Result`.

### Request flow and conventions

- Commands implement `ICommand`/`ICommand<T>` and queries implement `IQuery<T>`. Handlers return `Result`/`Result<T>`, and handlers are `internal sealed`.
- Handlers are registered by a Scrutor assembly scan in `AddApplication`, so a new handler is picked up automatically. There is no dispatcher: controllers inject the handler into the action method (e.g. `ICommandHandler<CreateRoomCommand, RoomSummaryResponse> handler`, inferred as `[FromServices]`), and `ChatHub` resolves handlers from its scoped `IServiceProvider`.
- When `result.IsFailure`, a controller returns `result.Error.ToActionResult()` ([ErrorMappingExtensions.cs](src/ChatService.API/Extensions/ErrorMappingExtensions.cs)), which maps the `HttpResponseStatusCodes` value carried on the `Error` to an HTTP result. To add a new failure mode, define it in the aggregate's `*Errors` class with `Error.NotFound/BadRequest/Unauthorized/Forbidden/Conflict(...)`. In the hub, a failed `Result` becomes a `HubException` with `error.ToHubMessage()`.
- Cross-cutting behavior is applied with Scrutor `TryDecorate` (`Application/Abstractions/Decorators/`). `LoggingDecorator` wraps commands and queries and is the outermost layer. `ValidationDecorator` wraps **commands only**: it runs every FluentValidation `IValidator<TCommand>` and, on failure, returns `Result.Failure` with a `ValidationError`, which `ToActionResult()` turns into a 400. Validators (internal ones included) are auto-registered from the Application assembly; they exist for `RegisterUser`, `CreateRoom`, `JoinRoom`, `JoinRoomByInvite`, `SendRoomMessage` and `SendDirectMessage`, with tests in `tests/ChatService.Application.UnitTests`. Queries are not validated: paging values are clamped in `MessagePaging` (page above `MaxPage` returns an empty page). Each `TryDecorate` call wraps the previous one, so the last one registered runs first.
- Controllers read the current user id with `User.GetUserId()` ([ClaimsPrincipalExtensions.cs](src/ChatService.API/Extensions/ClaimsPrincipalExtensions.cs)), from the `ClaimTypes.NameIdentifier` claim.
- Membership is checked in the Application layer (`SendRoomMessage`, `GetRoomMessages`, `CheckMembership`), so REST and the hub enforce the same rule.

### SignalR hub (`/chat`)

[ChatHub.cs](src/ChatService.API/Hubs/ChatHub.cs) is a typed `Hub<IChatClient>` with `[Authorize]`. `JwtBearerOptionsSetup` reads the token from the `access_token` query parameter, only on the `/chat` path, and the user id comes from the token (`Context.User.GetUserId()`); no hub method takes a sender id. Groups are named by `RoomGroups.For(roomId)` (`room-{id}`). `OnConnectedAsync` adds the connection to every room group the user belongs to and records it in `PresenceTracker` (singleton, in memory, single instance only), which raises `UserOnline`/`UserOffline` on a user's first and last connection. `RoomsController` uses `IHubContext<ChatHub, IChatClient>` and the tracker to subscribe or unsubscribe all of a user's connections on REST join/create/leave, and to send `UserJoinedRoom`/`UserLeftRoom`. Methods and events are listed in the README.

JWT validation (lifetime included) comes from the `Jwt` config section (`JwtOptionsSetup`) and is shared by REST and the hub.

CORS policy `ChatClient` allows only `http://localhost:5173`, the frontend dev server, with credentials enabled. It runs before authentication in the pipeline.
