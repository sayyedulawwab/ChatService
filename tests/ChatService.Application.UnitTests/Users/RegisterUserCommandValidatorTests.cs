using ChatService.Application.Users.Register;
using FluentValidation.Results;

namespace ChatService.Application.UnitTests.Users;

public class RegisterUserCommandValidatorTests
{
    private static readonly RegisterUserCommandValidator Validator = new();
    private static readonly RegisterUserCommand ValidCommand = new("Jane", "jane@example.com", "password1");

    [Fact]
    public void Validate_Should_ReturnNoErrors_WhenCommandIsValid()
    {
        ValidationResult result = Validator.Validate(ValidCommand);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" J ")]
    public void Validate_Should_ReturnError_WhenNameIsShorterThan2CharactersAfterTrimming(string name)
    {
        ValidationResult result = Validator.Validate(ValidCommand with { Name = name });

        ValidationAssert.HasSingleError(result, nameof(RegisterUserCommand.Name));
    }

    [Fact]
    public void Validate_Should_ReturnError_WhenNameIsLongerThan50Characters()
    {
        ValidationResult result = Validator.Validate(ValidCommand with { Name = new string('a', 51) });

        ValidationAssert.HasSingleError(result, nameof(RegisterUserCommand.Name));
    }

    [Fact]
    public void Validate_Should_ReturnError_WhenEmailIsNotAnEmailAddress()
    {
        ValidationResult result = Validator.Validate(ValidCommand with { Email = "jane.example.com" });

        ValidationAssert.HasSingleError(result, nameof(RegisterUserCommand.Email));
    }

    [Fact]
    public void Validate_Should_ReturnError_WhenEmailIsLongerThan200Characters()
    {
        ValidationResult result = Validator.Validate(ValidCommand with { Email = new string('a', 190) + "@example.com" });

        ValidationAssert.HasSingleError(result, nameof(RegisterUserCommand.Email));
    }

    [Fact]
    public void Validate_Should_ReturnError_WhenPasswordIsShorterThan8Characters()
    {
        ValidationResult result = Validator.Validate(ValidCommand with { Password = "1234567" });

        ValidationAssert.HasSingleError(result, nameof(RegisterUserCommand.Password));
    }

    [Fact]
    public void Validate_Should_ReturnError_WhenPasswordIsLongerThan72BytesInUtf8()
    {
        // 37 two-byte characters: 74 bytes, under 72 characters.
        ValidationResult result = Validator.Validate(ValidCommand with { Password = new string('é', 37) });

        ValidationAssert.HasSingleError(result, nameof(RegisterUserCommand.Password));
    }
}
