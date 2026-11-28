using System.Net;
using ChatService.Domain.Abstractions;

namespace ChatService.Domain.UnitTests.Abstractions;

public class ResultTests
{
    private static readonly Error SomeError = new("Test.Failed", "It failed", HttpStatusCode.BadRequest);

    [Fact]
    public void Failure_Should_Throw_WhenErrorIsNone()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(Error.None));
        Assert.Throws<ArgumentException>(() => Result.Failure<string>(Error.None));
    }

    [Fact]
    public void Value_Should_Throw_WhenResultIsFailure()
    {
        var result = Result.Failure<string>(SomeError);

        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void ImplicitConversion_Should_ReturnNullValueError_WhenValueIsNull()
    {
        string? value = null;

        Result<string> result = value;

        Assert.True(result.IsFailure);
        Assert.Equal(Error.NullValue, result.Error);
    }

    [Fact]
    public void ImplicitConversion_Should_ReturnSuccess_WhenValueIsNotNull()
    {
        Result<string> result = "value";

        Assert.True(result.IsSuccess);
        Assert.Equal("value", result.Value);
    }

    [Fact]
    public void ValidationErrorCollect_Should_KeepOnlyTheFailedResults()
    {
        Error other = new("Test.Other", "Also failed", HttpStatusCode.BadRequest);

        var error = ValidationError.Collect(Result.Success(), Result.Failure(SomeError), Result.Success("ok"), Result.Failure<int>(other));

        Assert.Equal([SomeError, other], error.Errors);
    }
}
