using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Users.SearchUsers;

/// <param name="Search">Part of a name; null or blank lists users by name.</param>
public record SearchUsersQuery(string? Search, Guid UserId) : IQuery<IReadOnlyList<UserResponse>>;
