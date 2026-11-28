# ChatService

ASP.NET Core 10 backend for a real-time chat application. Users register and log in with JWT authentication, create public or password-protected rooms, share rooms by invite link, chat in rooms and in one-to-one direct messages over a SignalR hub, and see typing indicators and who is online. Data is split across PostgreSQL (users, rooms, memberships) and MongoDB (conversations and messages). The matching React frontend is the `ChatClient` repo.

## Tech stack

- .NET 10, ASP.NET Core Web API, SignalR
- EF Core 10 with PostgreSQL (Npgsql, snake_case naming)
- MongoDB (official .NET driver)
- Redis (`IDistributedCache`)
- JWT bearer authentication
- FluentValidation, Scrutor, Swashbuckle (Swagger)
- xUnit v3, ArchUnitNET

## Architecture

Clean Architecture with CQRS (no MediatR), as four projects in `ChatService.slnx`:

| Project | Role |
|---|---|
| `src/ChatService.Domain` | Entities, repository interfaces, `Result`/`Error` types. References nothing. |
| `src/ChatService.Application` | Command and query handlers, one folder per use case |
| `src/ChatService.Infrastructure` | EF Core, MongoDB (including the BSON class maps), Redis, JWT, password hashing, migrations |
| `src/ChatService.API` | REST controllers and the SignalR hub |

Handlers are discovered by an assembly scan and injected directly into controller actions. Logging and validation are applied as Scrutor decorators. Architecture tests check the layer rules that project references can't enforce.

| Store | Entities |
|---|---|
| PostgreSQL | `User`, `Room`, `Member` |
| MongoDB | `Conversation`, `Message` |
| Redis | Registered (`ICacheRepository`) but not used by any feature at the moment |

Presence (who is online, and each user's connections) is held in memory by `PresenceTracker`, so it is correct for a single instance only.

## Prerequisites

- .NET 10 SDK
- Docker, for the local PostgreSQL, MongoDB and Redis

## Running locally

```bash
cp .env.example .env
docker compose up -d                                        # PostgreSQL :5433, MongoDB :27017, Redis :6380
dotnet run --project src/ChatService.API                    # http://localhost:5223, Swagger at /swagger
dotnet run --project src/ChatService.API --launch-profile https # https://localhost:7000
```

In the Development environment, pending EF Core migrations are applied automatically at startup. MongoDB has no migrations; indexes are created when the context is constructed.

Migrations (PostgreSQL only; `dotnet tool restore` installs the pinned `dotnet-ef`):

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/ChatService.Infrastructure --startup-project src/ChatService.API
```

## Tests

```bash
dotnet test --project tests/ChatService.Domain.UnitTests
dotnet test --project tests/ChatService.Application.UnitTests
dotnet test --project tests/ChatService.ArchitectureTests
```

The build treats every warning as an error (`AnalysisMode=All`, SonarAnalyzer, code style enforced from `.editorconfig`). CI runs the build and the three test projects on every pull request.

## Configuration

`appsettings.json` holds only environment-agnostic settings. Connection strings and the `Jwt` section live in `appsettings.Development.json`, which points at the compose services:

| Setting | Development default |
|---|---|
| `ConnectionStrings:Database` | PostgreSQL on `localhost:5433`, database `chat` |
| `ConnectionStrings:Redis` | `localhost:6380` |
| `MongoDatabaseOptions:ConnectionString` / `DatabaseName` | `mongodb://localhost:27017` / `ChatDB` |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:SecretKey` | See the file |

In any other environment supply these as environment variables using the `Section__Key` form, for example `ConnectionStrings__Database`, `ConnectionStrings__Redis`, `MongoDatabaseOptions__ConnectionString` and `Jwt__SecretKey`.

## API overview

All REST routes are under `/api` and require a bearer token unless noted. Errors are `{ name, description, code }`; a validation failure (400) adds `errors`. 403 means "not allowed" (wrong room password, not a member).

| Method and route | Description |
|---|---|
| `POST /api/users/register` | Register (`name`, `email`, `password`); anonymous |
| `POST /api/users/login` | Log in and receive an access token; anonymous. Unknown email and wrong password both return 401. |
| `GET /api/users?search=` | Find other users by name (max 20). Email is deliberately not searchable, so the endpoint can't confirm whether an address is registered. |
| `GET /api/rooms` | Rooms the caller belongs to plus all public rooms |
| `POST /api/rooms` | Create a room (`name`, optional `password`; with a password it is private). Also creates its conversation and makes the creator Admin. |
| `GET /api/rooms/{id}` | Room details; members and invite code only for members; 403 for a non-member of a private room |
| `POST /api/rooms/{id}/join` | Join (`password` for a private room) |
| `GET /api/rooms/invites/{code}` | Preview the room behind an invite link |
| `POST /api/rooms/invites/{code}/join` | Join through an invite link, no password needed; idempotent |
| `DELETE /api/rooms/{id}/membership` | Leave a room |
| `GET /api/rooms/{id}/messages?page&pageSize` | Room history, members only. Page 1 is the newest messages, each page oldest-first, with `hasMore`. |
| `GET /api/conversations/direct` | The caller's direct conversations, newest activity first, with the last message |
| `GET /api/conversations/direct/{userId}/messages?page&pageSize` | Direct message history with one user |

### SignalR hub

The hub is at `/chat` and uses `[Authorize]`: the client passes the JWT as the `access_token` query-string parameter (accepted only on this path), and an invalid or expired token fails the connection with 401. The caller's identity always comes from the token. On connect, the connection joins the group of every room the user belongs to; REST joins and leaves add or remove all of the user's live connections.

- Methods: `SendRoomMessage(roomId, content)` and `SendDirectMessage(recipientId, content)` (both return the saved message), `Typing(roomId)`, `TypingDirect(recipientId)`, `SubscribeToRoom(roomId)`, `UnsubscribeFromRoom(roomId)`, `GetOnlineUsers()`. Membership is checked on every room call; a failure throws a `HubException` with a readable message.
- Client events: `ReceiveMessage`, `ReceiveDirectMessage`, `UserTyping`, `UserTypingDirect`, `UserJoinedRoom`, `UserLeftRoom`, `UserOnline`, `UserOffline`.

## Known limitations

- CORS allows only `http://localhost:5173` (the ChatClient dev server).
- Presence is in memory, so a second instance would need a Redis-backed tracker and a SignalR backplane. Online status is visible to every signed-in user, not only to people who share a room.
- No refresh tokens: the access token lasts one hour, then the client must log in again. An open hub connection is not cut off when its token expires.
- The hub token travels in the query string, so it can appear in server or proxy access logs; don't log query strings in production.
- Message history pages by offset (capped at page 10,000); a message arriving between page loads can shift a page by one.
- A room whose last member or last admin leaves is kept, with no owner.
- Migrations run automatically only in Development; apply them yourself elsewhere. On an existing MongoDB, startup replaces the old plain `RoomId_1` conversation index with the unique one, which fails if a room already has two conversations.
- No integration tests yet: unit tests cover the domain and the validators.
