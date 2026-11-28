using ChatService.Application.Users.Login;
using ChatService.Application.Users.Logout;
using ChatService.Application.Users.Refresh;
using ChatService.Application.Users.SearchUsers;
using FluentValidation.Results;

namespace ChatService.Application.UnitTests.Users;

public class TokenCommandValidatorTests
{
    [Fact]
    public void LoginValidate_Should_ReturnError_WhenPasswordIsEmpty()
    {
        ValidationResult result = new LoginUserCommandValidator().Validate(new LoginUserCommand("jane@example.com", ""));

        ValidationAssert.HasSingleError(result, nameof(LoginUserCommand.Password));
    }

    [Fact]
    public void RefreshValidate_Should_ReturnError_WhenTokenIsLongerThan256Characters()
    {
        ValidationResult result = new RefreshAccessTokenCommandValidator().Validate(new RefreshAccessTokenCommand(new string('a', 257)));

        ValidationAssert.HasSingleError(result, nameof(RefreshAccessTokenCommand.RefreshToken));
    }

    [Fact]
    public void LogoutValidate_Should_ReturnError_WhenTokenIsEmpty()
    {
        ValidationResult result = new LogoutUserCommandValidator().Validate(new LogoutUserCommand(""));

        ValidationAssert.HasSingleError(result, nameof(LogoutUserCommand.RefreshToken));
    }

    [Fact]
    public void SearchUsersValidate_Should_ReturnError_WhenSearchIsLongerThan50Characters()
    {
        ValidationResult result = new SearchUsersQueryValidator().Validate(new SearchUsersQuery(new string('a', 51), Guid.NewGuid()));

        ValidationAssert.HasSingleError(result, nameof(SearchUsersQuery.Search));
    }

    [Fact]
    public void SearchUsersValidate_Should_ReturnNoErrors_WhenSearchIsNull()
    {
        ValidationResult result = new SearchUsersQueryValidator().Validate(new SearchUsersQuery(null, Guid.NewGuid()));

        Assert.True(result.IsValid);
    }
}
