using ChatService.Domain.Abstractions;
using ChatService.Domain.Users;

namespace ChatService.Domain.UnitTests.Users;

public class UserValueObjectTests
{
    [Fact]
    public void EmailCreate_Should_StoreTrimmedLowercase()
    {
        Result<Email> result = Email.Create("  Jane@Example.COM ");

        Assert.Equal("jane@example.com", result.Value.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("jane")]
    [InlineData("@example.com")]
    [InlineData("jane@")]
    [InlineData("jane@@example.com")]
    public void EmailCreate_Should_ReturnInvalid_WhenNotAnAddress(string? value)
    {
        Result<Email> result = Email.Create(value);

        Assert.Equal(Email.Invalid, result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("a")]
    [InlineData("  a  ")]
    public void UserNameCreate_Should_ReturnInvalid_WhenShorterThanTwoCharacters(string? value)
    {
        Result<UserName> result = UserName.Create(value);

        Assert.Equal(UserName.Invalid, result.Error);
    }

    [Fact]
    public void UserNameCreate_Should_ReturnInvalid_WhenTooLong()
    {
        Result<UserName> result = UserName.Create(new string('a', UserName.MaxLength + 1));

        Assert.Equal(UserName.Invalid, result.Error);
    }

    [Fact]
    public void RefreshTokenCreate_Should_StartActive()
    {
        DateTime now = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        var token = RefreshToken.Create(UserId.New(), "hash", now, now.AddDays(7));

        Assert.Null(token.RevokedOnUtc);
        Assert.False(token.IsRevoked);
        Assert.False(token.IsExpired(now));
    }

    [Theory]
    [InlineData("jane@@example.com")]
    [InlineData("jane@exa@mple.com")]
    public void EmailCreate_Should_ReturnInvalid_WhenItHasMoreThanOneAt(string value)
    {
        Result<Email> result = Email.Create(value);

        Assert.Equal(Email.Invalid, result.Error);
    }

    [Fact]
    public void EmailCreate_Should_ReturnInvalid_WhenTooLong()
    {
        Result<Email> result = Email.Create(new string('a', Email.MaxLength) + "@example.com");

        Assert.Equal(Email.Invalid, result.Error);
    }

    [Fact]
    public void RefreshTokenIsExpired_Should_BeTrue_FromTheExpiryTime()
    {
        DateTime now = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        var token = RefreshToken.Create(UserId.New(), "hash", now, now.AddDays(7));

        Assert.False(token.IsExpired(now.AddDays(7).AddTicks(-1)));
        Assert.True(token.IsExpired(now.AddDays(7)));
    }
}
