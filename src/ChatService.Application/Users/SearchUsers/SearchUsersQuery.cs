using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Users.SearchUsers;

public record SearchUsersQuery(string? search, long userId) : IQuery<List<UserSummaryResponse>>;
