using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;

namespace ChatService.Application.Users.SearchUsers;

internal sealed class SearchUsersQueryHandler(IUserQueryRepository userQueryRepository)
    : IQueryHandler<SearchUsersQuery, IReadOnlyList<UserResponse>>
{
    private const int MaxResults = 20;

    public async Task<Result<IReadOnlyList<UserResponse>>> HandleAsync(SearchUsersQuery request, CancellationToken cancellationToken)
    {
        // Name only: matching emails would let any user test whether an address is registered.
        IReadOnlyList<UserResponse> users = await userQueryRepository.SearchByNameAsync(
            request.Search?.Trim(),
            request.UserId,
            MaxResults,
            cancellationToken);

        return Result.Success(users);
    }
}
