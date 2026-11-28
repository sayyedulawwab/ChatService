# ChatService.Application — Conventions

Use-case layer: commands, queries, handlers, validators, responses and the ports Infrastructure implements. References Domain, EF Core (for `DbSet` and LINQ), FluentValidation, Scrutor and logging abstractions. **Not** Npgsql or MongoDB.

## Folder layout

```
Abstractions/
  Auth/        IAuthService (bcrypt: users and room passwords), IJwtService (access token, refresh token generation and hashing)
  Behaviors/   LoggingHandlers, ValidatingHandlers
  Data/        IApplicationDbContext
  Messaging/   ICommand, ICommand<T>, IQuery<T>, ICommandHandler<...>, IQueryHandler<...>
Exceptions/    ConcurrencyException, UniqueConstraintException
Conversations/ IConversationRepository, IMessageRepository, MessagePaging, responses, one folder per operation
Rooms/         responses, RoomAccess, RoomJoining, RoomResponses, rule extensions, one folder per operation
Users/         IUserQueryRepository, AuthTokensResponse, AccessTokenResponse, UserResponse, one folder per operation
DependencyInjection.cs
```

## Messaging and DI

- Handlers implement `HandleAsync(TRequest request, CancellationToken)`. Controllers inject the closed handler interface; there is no dispatcher.
- `AddApplication` scans this assembly for every handler (internal ones too), registers them scoped, and decorates **logging (outer) → validation → handler** for commands and queries. `AddValidatorsFromAssembly` registers validators.

## Commands and queries

- Positional records, one per file, PascalCase parameters, **primitives only** (`Guid`, `string`, `int`). The acting user is a `Guid UserId` (or `SenderId`) supplied by the caller from the token.
- Create commands return the new id (`ICommand<Guid>`). Join and send return a response the API broadcasts (`JoinRoomResponse`, `MessageResponse`). Login and refresh are commands because they store a refresh token.

## Handlers

`internal sealed` with a primary constructor. Depend on `IApplicationDbContext`, the repositories, Application ports and `TimeProvider`; never on Infrastructure types. Order:

1. Build value objects (`RoomName.Create`, `MessageContent.Create`); on failure return `ValidationError.Collect(...)`.
2. Load each referenced entity (`AsNoTracking()` when nothing changes); missing → `{Entity}Errors.NotFound`.
3. Business checks (membership through `RoomAccess.CheckMemberAsync`, duplicates).
4. Change state only through domain methods; propagate their `Result`.
5. `dbContext.{Set}.Add` new aggregates; tracked ones need nothing.
6. `SaveChangesAsync` once, never on a failure path. Work that can't commit in one save (an `ExecuteUpdateAsync` plus tracked changes, as in refresh) goes inside `dbContext.ExecuteInTransactionAsync`. Catch `UniqueConstraintException`/`ConcurrencyException` only where a race is expected.
7. Return the id or response (implicit `Result<T>`).

Load many entities by id in one query (`ids.Contains(user.Id)`), never one per item. Mongo writes happen after the PostgreSQL save and are idempotent (see the root guide).

## Validators

`public class {Request}Validator : AbstractValidator<{Request}>`, parameterless constructor, lambda parameter `c` (commands) or `q` (queries). Every command has one, and so does every query with user input (paging: `Page` 1–10,000, `PageSize` 1–100; search ≤ 50). Lengths come from the value object constants. Passwords are capped at 72 UTF-8 bytes (`IAuthService.MaxPasswordBytes`, bcrypt's limit) through `RoomPassword()` or the register rule.

## Responses

`public sealed class {X}Response` with `{ get; init; }` properties (`required` for reference types). Flatten value objects (`room.Name.Value`, `room.Id.Value`), enums with `.ToString()`. Map inline or through the small `RoomResponses` helpers; no mapper classes.

## Auth use cases

- Register: `UserName` and `Email` value objects → duplicate check → bcrypt hash → `User.Create`. A `UniqueConstraintException` on save also returns `UserErrors.AlreadyExists`.
- Login: unknown email runs `VerifyAgainstDummyHash`, and it and a wrong password both return `UserErrors.InvalidCredentials`. Rehash when the work factor changed. Issues an access token and a `RefreshToken` row holding only the hash; returns `AuthTokensResponse` (the API puts the refresh token in the cookie).
- Refresh: hash the presented token and look it up. Unknown or expired → `UserErrors.InvalidRefreshToken` (401). Already revoked, or lost the conditional revoke (`ExecuteUpdateAsync … RevokedOnUtc == null`) to a concurrent request → revoke all of the user's tokens, then 401. Otherwise rotate.
- Logout revokes the presented token and always succeeds.
