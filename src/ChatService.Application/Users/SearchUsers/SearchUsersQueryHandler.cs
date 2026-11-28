using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Users;

namespace ChatService.Application.Users.SearchUsers;

internal sealed class SearchUsersQueryHandler : IQueryHandler<SearchUsersQuery, List<UserSummaryResponse>>
{
    private const int MaxResults = 20;

    private readonly IUserRepository _userRepository;

    public SearchUsersQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<List<UserSummaryResponse>>> Handle(SearchUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await _userRepository.Search(request.search?.Trim(), request.userId, MaxResults);

        return users
            .Select(user => new UserSummaryResponse { Id = user.Id, Name = user.Name })
            .ToList();
    }
}
