# ChatService

ASP.NET Core 10 backend for a real-time chat application. Users register and log in with JWT authentication, create and join rooms, and exchange messages over a SignalR hub. Data is split across PostgreSQL (users and rooms), MongoDB (conversations and messages) and Redis (SignalR connection state and recent room messages). The matching React frontend is the `ChatClient` repo.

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
| Redis | SignalR connection state, recent messages per room |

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
dotnet test --project tests/ChatService.ArchitectureTests
```

The build treats every warning as an error (`AnalysisMode=All`, SonarAnalyzer, code style enforced from `.editorconfig`). CI runs the build and both test projects on every pull request.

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

All REST routes are under `/api`. Controllers require a bearer token unless noted.

| Method and route | Description |
|---|---|
| `POST /api/users/register` | Register a user (`name`, `email`, `password`); anonymous |
| `POST /api/users/login` | Log in (`email`, `password`) and receive an access token; anonymous |
| `POST /api/rooms` | Create a room (`name`, `password`) |
| `GET /api/rooms/{id}` | Get a room |
| `PUT /api/rooms` | Join a room (`roomId`) |
| `POST /api/conversations` | Create a conversation (`roomId`, `participants`) |
| `GET /api/conversations/{roomId}` | Get messages for a room's conversation (paged with `page` and `pageSize`); marked anonymous |

Creating a room does not create its conversation; the client calls `POST /api/conversations` separately, and sending a message fails until the conversation exists.

### SignalR hub

The hub is at `/chat`. The client passes the JWT as the `access_token` query-string parameter; the hub validates it itself and aborts the connection if it is invalid.

- Methods: `JoinSpecificChatRoom`, `SendMessage(roomId, senderId, content)`, `Typing(roomId, username)`
- Client events: `UserJoined`, `UserLeft`, `ReceiveMessage`, `UserTyping`, `Error`

## Known limitations

- CORS allows only `http://localhost:5173` (the ChatClient dev server).
- No FluentValidation validators are defined yet, so the validation decorator has nothing to run.
- No integration tests yet.
