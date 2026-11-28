# ChatService.IntegrationTests — Conventions

End-to-end tests over **real HTTP and SignalR WebSockets** against the full API host (`WebApplicationFactory<Program>`) and **real PostgreSQL and MongoDB** containers (Testcontainers, the same images as `compose.yml`). Docker must be running.

- xUnit v3, default `Assert.*` only, no mocking library.
- One `IntegrationTestFactory` for the whole run (`[assembly: AssemblyFixture]` in `Infrastructure/AssemblySetup.cs`): one container of each and one host. Tests share them, so they run one at a time.
- The factory runs the host in Development (so startup migrates and seeds, then tests reset), with a random `Jwt:SecretKey`, bcrypt work factor 10 and rate limits raised out of the way. `ClientOptions.BaseAddress` is `https://localhost` so `Secure` cookies are sent.

## Helpers

- `ResetDatabasesAsync()`: Respawn on PostgreSQL (keeps `__EFMigrationsHistory`) and `DeleteMany` on the Mongo collections (keeps the indexes). **Every test starts with it.**
- `CreateUserAsync(name)`: registers through the API (a real user row); `TestUser.Client` signs in through the test scheme (`Authorization: Test` plus `X-Test-User-Id`/`X-Test-User-Name`, `TestAuthenticationHandler`), as in EcommerceApp. Any request without `Authorization: Test` goes through the real JWT cookie handler (policy scheme `TestOrCookie`).
- Auth tests use real cookies: `LoginAsync(user)` returns the login response, `SetCookies.GetValue(response, AuthCookieNames.…)` reads a token, `CreateClientWithCookies(accessToken, refreshToken)` sends exactly those cookies (no cookie jar).
- Every client sends `X-CSRF: 1` (`ConfigureClient`); `CsrfHeaderTests` removes it.
- `CreateHubConnection(user)` (test scheme) or `CreateHubConnection(accessToken)` (cookie on the handshake): WebSockets, negotiation skipped.
- `RoomData.CreateAsync` / `GetAsync`, `ProblemAssert.HasCodeAsync(response, status, code)`, `ExecuteScopeAsync` for direct `ApplicationDbContext` checks.

## Rules

- `public sealed class {Action}Tests(IntegrationTestFactory factory)`; names `{Action}_Should{Outcome}_When{Condition}`; `// Arrange`, `// Act`, `// Assert` in every test.
- Assert the status first, then persisted state in a fresh scope; on a failure path assert nothing was stored.
- Failures are ProblemDetails: assert the `code` with `ProblemAssert`.
- One 400 test per endpoint; validator permutations live in `ChatService.Application.UnitTests`.
- A rule backed by a unique index gets a concurrency test (`Task.WhenAll`, one success, the rest 409, one row).
- Pass `TestContext.Current.CancellationToken` to async calls.
