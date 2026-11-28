# ChatService.Domain — Conventions

Pure domain model with **no project or package dependencies** (BCL only, e.g. `System.Net.HttpStatusCode` for error codes). Persistence mapping lives in Infrastructure: EF configurations for PostgreSQL, `BsonClassMap`s and serializers for MongoDB.

## Folder layout

```
Abstractions/   Entity<TId>, Result, Result<T>, Error, ValidationError
Users/          User, UserId, UserName, Email, RefreshToken, RefreshTokenId, UserErrors
Rooms/          Room, RoomId, RoomName, Member, MemberId, Role, RoomErrors
Conversations/  Conversation, ConversationId, Message, MessageId, MessageContent, ConversationErrors
```

There are no domain events yet; add `AggregateRoot<TId>` and a dispatcher only when a use case needs a side effect.

## Entities

- `public sealed class {Entity} : Entity<{Entity}Id>`. `Id` comes from the base (`{ get; init; }`).
- A private constructor with every persisted field; EF Core and the Mongo driver use it. No parameterless constructor is needed (no owned types).
- All properties `{ get; private set; }`, typed as value objects and ids (`RoomName`, `UserId`), plain types only where no VO exists (`PasswordHash`, `InviteCode`).
- `static Create(...)` generates the id with `{Entity}Id.New()` and takes `createdOnUtc` from the caller; the domain never reads the clock. When the entity has rules beyond its value objects, `Create` returns `Result<T>` (`Conversation.CreateDirect` rejects messaging yourself).
- Methods that enforce invariants return `Result` and change nothing on failure: `Room.AddMember` (`RoomErrors.MemberAlreadyExists`), `Room.RemoveMember` (`RoomErrors.NotMember`).
- `Room` owns its `Member`s: `IReadOnlyList<Member> Members` over a private list, changed only through `AddMember`/`RemoveMember`. `Room.Create` adds the creator as `Role.Admin`. `Member.Create` is `internal`.
- Other aggregates are referenced by id (`Member.UserId`, `Message.SenderId`). `Message.SenderName` is copied from the sender when written, so history reads need no user lookup.
- Enums have explicit values starting at 1 (`Role.Member = 1`, `Admin = 2`).

## Strongly typed ids

```csharp
public record RoomId(Guid Value)
{
    public static RoomId New() => new(Guid.CreateVersion7());
}
```

UUIDv7, so PostgreSQL inserts in order and Mongo message ids sort by time (used as a tie-break in history pages).

## Value objects

Records with a private constructor, `public static Result<T> Create(string?)`, a `public static readonly Error Invalid`, a `MaxLength` const and a get-only `Value`. They trim input. `Email` also lowercases. Validators repeat the length rules for early per-field 400s; the value object is the guarantee.

| Value object | Rule |
|---|---|
| `UserName` | 2–50 characters |
| `Email` | one `@` with text on both sides, ≤ 200, stored lowercase |
| `RoomName` | 1–100 characters |
| `MessageContent` | 1–4000 characters |

## Errors

One `static class {Entity}Errors` per module with `public static readonly Error X = new("{Entity}.{Reason}", "...", HttpStatusCode.Y)`. Choose the status by meaning: missing → `NotFound`, duplicate → `Conflict`, invalid input → `BadRequest`, bad credentials → `Unauthorized`, not allowed (wrong room password, not a member) → `Forbidden`. A status not mapped in `API/Extensions/ErrorMappingExtensions.cs` becomes a 500. Tests assert equality against these instances.
