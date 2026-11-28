# ChatService.IntegrationTests — Conventions

End-to-end tests over **real HTTP and SignalR WebSockets** against the full API host (`WebApplicationFactory<Program>`) and **real PostgreSQL and MongoDB** containers (Testcontainers, the same images as `compose.yml`). Docker must be running.

- xUnit v3, default `Assert.*` only, no mocking library.
- One `IntegrationTestFactory` for the whole run (`[assembly: AssemblyFixture]` in `Infrastructure/AssemblySetup.cs`): one container of each and one host. Tests share them, so they run one at a time.
- The factory runs the host in Development (so startup migrates and seeds, then tests reset), with a random `Jwt:SecretKey`, bcrypt work factor 10 and rate limits raised out of the way. `ClientOptions.BaseAddress` is `https://localhost` so the cookie jar sends the `Secure` refresh cookie.

## Helpers

- `ResetDatabasesAsync()`: Respawn on PostgreSQL (keeps `__EFMigrationsHistory`) and `DeleteMany` on the Mongo collections (keeps the indexes). **Every test starts with it.**
- `CreateUserAsync(name)`: registers and signs in through the API; the returned `TestUser.Client` sends the bearer token and holds the refresh cookie. Auth is always real; there is no test authentication scheme.
- `CreateHubConnection(accessToken)`: WebSockets, negotiation skipped, token in the `access_token` query string as a browser sends it.
- `RoomData.CreateAsync` / `GetAsync`, `ProblemAssert.HasCodeAsync(response, status, code)`, `ExecuteScopeAsync` for direct `ApplicationDbContext` checks.

## Rules

- `public sealed class {Action}Tests(IntegrationTestFactory factory)`; names `{Action}_Should{Outcome}_When{Condition}`; `// Arrange`, `// Act`, `// Assert` in every test.
- Assert the status first, then persisted state in a fresh scope; on a failure path assert nothing was stored.
- Failures are ProblemDetails: assert the `code` with `ProblemAssert`.
- One 400 test per endpoint; validator permutations live in `ChatService.Application.UnitTests`.
- A rule backed by a unique index gets a concurrency test (`Task.WhenAll`, one success, the rest 409, one row).
- Pass `TestContext.Current.CancellationToken` to async calls.
