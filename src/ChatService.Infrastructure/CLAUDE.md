# ChatService.Infrastructure — Conventions

Implements the Application ports: EF Core + Npgsql for PostgreSQL (snake_case), the MongoDB driver for conversations and messages, JWT and bcrypt.

## Folder layout

```
ApplicationDbContext.cs   DbContext + IApplicationDbContext, exception translation
Auth/                     AuthService (bcrypt), PasswordHashingOptions, JwtService, JwtOptions(+Setup, +Validator), JwtBearerOptionsSetup, AuthCookieNames
Configurations/           {Entity}Configuration : IEntityTypeConfiguration<{Entity}>
Data/                     MongoDbContext, MongoDatabaseOptions, ValueObjectSerializer, DataSeeder (Development)
Health/                   DatabaseHealthCheck, MongoHealthCheck (behind GET /health)
Migrations/               EF generated code: never hand-edit
Repositories/             ConversationRepository, MessageRepository (MongoDB), UserQueryRepository (provider SQL)
DependencyInjection.cs    AddInfrastructure(services, configuration)
```

## EF Core

- One `DbSet<T>` per aggregate root on `IApplicationDbContext` (`Users`, `RefreshTokens`, `Rooms`); `Member` loads through `Room.Members`.
- Configurations are `internal sealed`, call `ToTable("{snake_plural}")`, convert every id with `HasConversion(id => id.Value, value => new XId(value))` plus `ValueGeneratedNever()` on keys (ids come from the domain, so a new `Member` found in `Room.Members` is an insert), and convert value objects through their factory (`UserName.Create(value).Value`: an invalid stored value is a bug).
- `Room.Members` is a cascade-delete owned collection mapped through its backing field; removing a member deletes the row. `members (user_id, room_id)`, `users.email`, `rooms.invite_code` and `refresh_tokens.token_hash` are unique.
- `SaveChangesAsync` rethrows `DbUpdateConcurrencyException` as `ConcurrencyException` and PostgreSQL 23505 as `UniqueConstraintException` (with the constraint name).
- Migrations: `dotnet ef migrations add <Name> --project src/ChatService.Infrastructure --startup-project src/ChatService.API`. Check the generated `Up`/`Down` holds only the intended change. They run at startup in Development only.

## MongoDB

- `MongoDbContext` is a singleton. Its static constructor registers `ValueObjectSerializer`s (ids as standard-representation Guids, `UserName`/`MessageContent` as strings) and class maps (`Entity<TId>` maps `Id`; no id generator, ids come from the domain), so the Domain carries no attributes. Its constructor creates the indexes: `ux_room_conversation`, `ux_direct_conversation`, `ix_participants`, `ix_conversation_created`.
- Collections are `conversations` and `messages`. `InsertOrGetExistingAsync` turns a duplicate-key insert into "return the stored one", which makes conversation creation safe to race. `MarkActivityAsync` only moves `UpdatedOnUtc` forward.

## Query repository

Hand-written SQL goes through Dapper on the singleton `NpgsqlDataSource`, as EcommerceApp's `ProductQueryRepository` does. `UserQueryRepository.SearchByNameAsync` selects straight into `UserResponse`, with an `ILIKE '%' || @Term || '%' ESCAPE '\'` filter whose term is escaped by `EscapeLikePattern`. The SQL is constant strings (pick one, never interpolate), which also keeps Sonar's S2077 quiet.

## Auth

- `JwtService` issues HS256 access tokens with `JsonWebTokenHandler`: claims `NameIdentifier` (user id), `Email`, `Name`; lifetime `Jwt:AccessTokenLifetimeMinutes` (15). Refresh tokens are 32 random bytes, Base64Url; stored as SHA-256 hex.
- `JwtBearerOptionsSetup` validates issuer, audience, lifetime (30 s skew), signing key and algorithm (HS256 only), and reads the token only from the `__Host-access_token` cookie (an `Authorization` header is ignored), on REST and the hub alike.
- `JwtOptionsValidator` (run by `ValidateOnStart`) fails startup without a `Jwt:SecretKey` of at least 32 bytes. The build-time OpenAPI generator (`GetDocument.Insider`) is the one host that skips it.
- `AuthService`: bcrypt work factor `PasswordHashing:WorkFactor` (12, range 10–16); `VerifyPassword` returns false for a value that isn't a bcrypt hash.

## Dependency injection

`TimeProvider.System` (singleton), `ApplicationDbContext` + `IApplicationDbContext` (scoped), `MongoDbContext` (singleton), the repositories (scoped), `IJwtService`/`IAuthService` (singleton), health checks `database` and `mongo`. Configuration is bound with `IConfigureOptions<T>` setup classes or `BindConfiguration`.
