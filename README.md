# ChatService

ASP.NET Core 10 backend for a real-time chat application. Users register and sign in (a short-lived access token plus a rotating refresh token in an httpOnly cookie), create public or password-protected rooms, share rooms by invite link, chat in rooms and in one-to-one direct messages over a SignalR hub, and see typing indicators and who is online. Data is split across PostgreSQL (users, refresh tokens, rooms, memberships) and MongoDB (conversations and messages). The matching React frontend is the `ChatClient` repo.

## Tech stack

- .NET 10, ASP.NET Core Web API (controllers, Asp.Versioning), SignalR
- EF Core 10 with PostgreSQL (Npgsql, snake_case naming); Dapper for hand-written SQL
- MongoDB (official .NET driver)
- JWTs (`JsonWebTokenHandler`) in HttpOnly cookies with a CSRF header, bcrypt password hashing, rate limiting on `/auth`
- FluentValidation, Scrutor, Microsoft.AspNetCore.OpenApi with Swagger UI
- xUnit v3, ArchUnitNET, Testcontainers, Respawn

## Architecture

Clean Architecture with CQRS (no MediatR), as four projects in `ChatService.slnx`:

| Project | Role |
|---|---|
| `src/ChatService.Domain` | Entities, value objects, strongly typed ids, `Result`/`Error`. References nothing. |
| `src/ChatService.Application` | Command and query handlers, one folder per use case, and the ports Infrastructure implements (`IApplicationDbContext`, the Mongo repositories) |
| `src/ChatService.Infrastructure` | EF Core, MongoDB (including the BSON class maps), JWT, bcrypt, migrations, health checks |
| `src/ChatService.API` | Versioned REST controllers, the SignalR hub, ProblemDetails error mapping |

Handlers are discovered by an assembly scan and injected directly into controller actions. Logging and validation (commands and queries) are applied as Scrutor decorators. Handlers use the PostgreSQL aggregates through `IApplicationDbContext`. Ids are UUIDv7 Guids created in the domain. Architecture tests check the layer rules that project references can't enforce. The per-project `CLAUDE.md` files describe the conventions in detail.

| Store | Entities |
|---|---|
| PostgreSQL | `User`, `RefreshToken`, `Room` (with its `Member`s) |
| MongoDB | `Conversation`, `Message` |

Presence (who is online, and each user's connections) is held in memory by `PresenceTracker`, so it is correct for a single instance only.

## Prerequisites

- .NET 10 SDK
- Docker, for the local PostgreSQL and MongoDB and for the integration tests

## Running locally

```bash
cp .env.example .env
docker compose up -d                                    # PostgreSQL :5433, MongoDB :27017

# The JWT signing key is in no committed file, and the API refuses to start without one (at least 32 bytes).
dotnet user-secrets set "Jwt:SecretKey" "$(openssl rand -base64 48)" --project src/ChatService.API

dotnet run --project src/ChatService.API                # http://localhost:5223, Swagger UI at /swagger
```

In the Development environment, startup applies pending EF Core migrations and, when the `users` table is empty, seeds five accounts (`alice@example.com`, `bob@`, `carol@`, `dave@`, `erin@`, all with password `test1234`) and three rooms, including a private one whose password is also `test1234`. To start fresh, drop the `chat` database (or the Postgres volume). MongoDB has no migrations; indexes are created when the context is constructed.

Migrations (PostgreSQL only; `dotnet tool restore` installs the pinned `dotnet-ef`):

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/ChatService.Infrastructure --startup-project src/ChatService.API
```

Every build regenerates the OpenAPI document at `src/ChatService.API/ChatService.API.json`. ChatClient generates its request and response types from it, so commit it with any API change.

## Tests

```bash
dotnet test --project tests/ChatService.Domain.UnitTests
dotnet test --project tests/ChatService.Application.UnitTests     # validators
dotnet test --project tests/ChatService.ArchitectureTests
dotnet test --project tests/ChatService.IntegrationTests          # Docker must be running
```

The integration tests run the real API host against PostgreSQL and MongoDB containers, over HTTP and SignalR WebSockets, with real tokens. The build treats every warning as an error (`AnalysisMode=All`, SonarAnalyzer, code style enforced from `.editorconfig`). CI runs the build and all four test projects on every pull request.

## Configuration

`appsettings.json` holds only environment-agnostic settings. `appsettings.Development.json` points at the compose services:

| Setting | Development default |
|---|---|
| `ConnectionStrings:Database` | PostgreSQL on `localhost:5433`, database `chat` |
| `MongoDatabaseOptions:ConnectionString` / `DatabaseName` | `mongodb://localhost:27017` / `ChatDB` |
| `Jwt:Issuer`, `Jwt:Audience` | `ChatService` |
| `Jwt:SecretKey` | none: user-secrets or `Jwt__SecretKey` |
| `Jwt:AccessTokenLifetimeMinutes` / `RefreshTokenLifetimeDays` | 15 / 7 |
| `Cors:AllowedOrigins` | `http://localhost:5173` (the ChatClient dev server) |
| `PasswordHashing:WorkFactor` | 12 (bcrypt, 10 to 16) |
| `RateLimiting:Credentials:PermitLimit` / `RateLimiting:Tokens:PermitLimit` | 5 / 30 per 60 s per client IP |

In any other environment supply these as environment variables using the `Section__Key` form, for example `ConnectionStrings__Database`, `MongoDatabaseOptions__ConnectionString`, `Jwt__SecretKey` and `Cors__AllowedOrigins__0`.

## API overview

All REST routes are under `/api/v1` and require the access token cookie unless noted. Every request that changes data (anything but GET, HEAD, OPTIONS), including login, must send the header `X-CSRF: 1`, or it gets 403 `Request.MissingCsrfHeader`. Errors are RFC 9457 ProblemDetails (`application/problem+json`) with a `code` extension such as `Room.NotMember`; a validation failure (400) adds `errors`. 403 means "not allowed" (wrong room password, not a member). `GET /health` is anonymous and returns only `Healthy` or `Unhealthy`.

| Method and route | Description |
|---|---|
| `POST /api/v1/auth/register` | Register (`name`, `email`, `password`); anonymous |
| `POST /api/v1/auth/login` | Sets both token cookies and returns 204 with no body; anonymous. Unknown email and wrong password both return 401. |
| `POST /api/v1/auth/refresh` | Rotates both cookies, 204; anonymous (the refresh cookie is the credential) |
| `POST /api/v1/auth/logout` | Revokes the refresh token and clears both cookies; always 204 |
| `GET /api/v1/users/me` | The signed-in user's id and name |
| `GET /api/v1/users?search=` | Find other users by name (max 20). Email is deliberately not searchable, so the endpoint can't confirm whether an address is registered. |
| `GET /api/v1/rooms` | Rooms the caller belongs to plus all public rooms |
| `POST /api/v1/rooms` | Create a room (`name`, optional `password`; with a password it is private). Returns 201 `{ id }`; the creator becomes Admin. |
| `GET /api/v1/rooms/{id}` | Room details; members and invite code only for members; 403 for a non-member of a private room |
| `POST /api/v1/rooms/{id}/join` | Join (`password` for a private room) |
| `GET /api/v1/rooms/invites/{code}` | Preview the room behind an invite link |
| `POST /api/v1/rooms/invites/{code}/join` | Join through an invite link, no password needed; idempotent |
| `DELETE /api/v1/rooms/{id}/membership` | Leave a room |
| `GET /api/v1/rooms/{id}/messages?page&pageSize` | Room history, members only. Page 1 is the newest messages, each page oldest-first, with `hasMore`. `pageSize` is 1 to 100. |
| `GET /api/v1/conversations/direct` | The caller's direct conversations, newest activity first, with the last message |
| `GET /api/v1/conversations/direct/{userId}/messages?page&pageSize` | Direct message history with one user |

### Sessions

Both tokens travel only in `HttpOnly` (page scripts can't read them), `Secure`, `SameSite=Strict` cookies. The access token (15 minutes) is the session cookie `__Host-access_token` on `Path=/`. The refresh token is a random 32-byte value in `__Secure-refresh_token` on `Path=/api/v1/auth`, so only the auth endpoints receive it; only its SHA-256 hash is stored. The cookie prefixes make the browser enforce `Secure` and the path. SameSite stops other sites from sending the cookies, and the `X-CSRF` header stops a same-site page (such as a sibling subdomain) from forging a write: it can't add a custom header without a CORS preflight, which is allowed only for `Cors:AllowedOrigins`. The client and the API must therefore be on the same site. Every refresh revokes the presented token and issues a new one. A token used again after it was rotated or logged out revokes all of that user's tokens, so a stolen copy stops working as soon as either party uses it; of two concurrent refreshes with the same token, at most one wins.

### SignalR hub

The hub is at `/chat` and uses `[Authorize]`: the browser sends the access token cookie on the negotiate request and the WebSocket handshake, and an invalid or expired token fails the connection with 401. Browsers apply no CORS to WebSockets, so the API refuses any hub request whose `Origin` isn't in `Cors:AllowedOrigins` (403 `Request.OriginNotAllowed`). The caller's identity always comes from the token. On connect, the connection joins the group of every room the user belongs to; REST joins and leaves add or remove all of the user's live connections.

- Methods: `SendRoomMessage(roomId, content)` and `SendDirectMessage(recipientId, content)` (both return the saved message), `Typing(roomId)`, `TypingDirect(recipientId)`, `SubscribeToRoom(roomId)`, `UnsubscribeFromRoom(roomId)`, `GetOnlineUsers()`. Membership is checked on every room call; a failure throws a `HubException` with a readable message.
- Client events: `ReceiveMessage`, `ReceiveDirectMessage`, `UserTyping`, `UserTypingDirect`, `UserJoinedRoom`, `UserLeftRoom`, `UserOnline`, `UserOffline`.

## Known limitations

- Presence is in memory, so a second instance would need a shared tracker and a SignalR backplane. Online status is visible to every signed-in user, not only to people who share a room.
- An open hub connection is not cut off when its access token expires; the client reconnects with a fresh token when it needs to.
- Rate limits are per client IP. Behind a reverse proxy every client shares the proxy's address until forwarded headers from that proxy are trusted.
- Message history pages by offset (capped at page 10,000); a message arriving between page loads can shift a page by one.
- A room whose last member or last admin leaves is kept, with no owner.
- Migrations run automatically only in Development; apply them yourself elsewhere.
