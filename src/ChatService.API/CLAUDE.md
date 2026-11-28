# ChatService.API — Conventions

HTTP and hub layer: versioned controllers and `ChatHub` map requests to commands and queries, call the handler, and map the `Result`. No business logic.

## Folder layout

```
Controllers/{Resource}/   {Resource}Controller + {Verb}{Entity}Request records; IdResponse
Extensions/               ErrorMappingExtensions, ClaimsPrincipalExtensions, DevelopmentDatabaseExtensions, ApplicationBuilderExtensions
Hubs/                     ChatHub, IChatClient, PresenceTracker, RoomGroups
Infrastructure/           ExceptionHandler, RateLimitingSetup + RateLimitOptions, RefreshTokenCookie, NonNullablePropertiesRequiredTransformer
DependencyInjection.cs    AddPresentation()
Program.cs
```

Resources: `auth`, `users`, `rooms`, `conversations`.

## Controllers

- `[Route("api/v{v:apiVersion}/{resource}")]`, `[ApiController]`, `[Authorize]` (not on `AuthController`), `[MapToApiVersion(1)]` on every action, `[ProducesResponseType<T>]` for the success body (the OpenAPI document and the generated client depend on it).
- Primary constructor (empty unless it needs the hub context). Handler injected as an action parameter; order: route values, body/query, handler, `CancellationToken` (query defaults after it).
- Current user: `User.GetUserId()` (the `NameIdentifier` claim, as a `Guid`). Never accept a user id from the body.
- One `if (result.IsFailure) { return result.Error.ToActionResult(); }`, then: create 201 `IdResponse`, get/list 200, join 200 room summary, leave/logout 204.

## Errors

Every failure is RFC 9457 ProblemDetails. `ErrorMappingExtensions.ToProblemDetails` is the only place `Error.Code` maps to a status (400, 401, 403, 404, 409, 429, else 500), with `code` = `Error.Name` and, for `ValidationError`, `errors: [{ code, detail }]`. `ExceptionHandler` returns 409 `Concurrency.Conflict` for `ConcurrencyException`, the request's own status with `Request.Invalid` for `BadHttpRequestException`, nothing for a request the client aborted, and a fixed 500 `Server.Failure` for anything else. Responses the framework produces itself carry no `code`: `UseStatusCodePages` gives the empty 401, 403 and 404 (authentication, unknown route) a plain ProblemDetails body, and unbindable JSON gets `[ApiController]`'s `ValidationProblemDetails`. A global `ProducesDefaultResponseType(ProblemDetails)` filter documents it for every action.

## Auth endpoints and the refresh cookie

- `register` and `login` use rate-limit policy `credentials` (5/min per IP); `refresh` and `logout` use `tokens` (30/min). Over the limit is 429 with `Retry-After`.
- Login and refresh write the refresh token with `RefreshTokenCookie.Write` and return only `AccessTokenResponse` in the body. The cookie is `chat_refresh_token`: `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api/v1/auth`. Refresh without a cookie is 401 `User.InvalidRefreshToken`; a failed refresh clears the cookie. Logout revokes when a cookie is present and always clears it.

## Hub

`ChatHub` is `[Authorize]`, mapped at `/chat` (the path `JwtBearerOptionsSetup` reads the query token on). Identity always comes from the token. Hub methods resolve handlers from `IServiceProvider` and turn a failed `Result` into a `HubException` (`ToHubMessage`), whose message reaches the client. `RoomsController` uses `IHubContext<ChatHub, IChatClient>` and `PresenceTracker` to move a user's connections in and out of `room-{id}` groups on create, join and leave, and announces `UserJoinedRoom`/`UserLeftRoom`.

## Program, configuration, OpenAPI

- Registration: `AddApplication()` → `AddPresentation(configuration)` → `AddInfrastructure(configuration)` → API versioning (URL segment only).
- Pipeline: Development only `UseSwaggerWithUi()` and `PrepareDevelopmentDatabaseAsync()`; then `UseExceptionHandler` → `UseStatusCodePages` → `UseCors` → `UseAuthentication` → `UseAuthorization` → `UseRateLimiter` → controllers, hub, `/health` (anonymous, status only).
- CORS policy `ChatClient` allows the origins in `Cors:AllowedOrigins` with credentials (the refresh cookie needs them, so never `*`).
- Every build writes `ChatService.API.json` (Microsoft.AspNetCore.OpenApi). `NonNullablePropertiesRequiredTransformer` marks non-nullable properties required so generated clients don't treat ids as optional.
- Don't add `public partial class Program;` (.NET 10 makes the top-level `Program` public).
