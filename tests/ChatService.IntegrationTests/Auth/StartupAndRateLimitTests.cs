using System.Net;
using System.Net.Http.Json;
using ChatService.API.Controllers.Auth;
using ChatService.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace ChatService.IntegrationTests.Auth;

public sealed class StartupAndRateLimitTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task Login_ShouldReturnTooManyRequestsWithRetryAfter_WhenTheCredentialsLimitIsUsedUp()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        await using WebApplicationFactory<Program> limited = WithSettings(("RateLimiting:Credentials:PermitLimit", "2"));
        using HttpClient client = limited.CreateClient();
        var request = new LoginUserRequest("nobody@example.com", IntegrationTestFactory.Password);

        // Act
        HttpResponseMessage[] responses =
        [
            await client.PostAsJsonAsync("/api/v1/auth/login", request, TestContext.Current.CancellationToken),
            await client.PostAsJsonAsync("/api/v1/auth/login", request, TestContext.Current.CancellationToken),
            await client.PostAsJsonAsync("/api/v1/auth/login", request, TestContext.Current.CancellationToken)
        ];

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, responses[0].StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, responses[1].StatusCode);
        await ProblemAssert.HasCodeAsync(responses[2], HttpStatusCode.TooManyRequests, "RateLimit.Exceeded");
        Assert.NotNull(responses[2].Headers.RetryAfter);
    }

    [Theory]
    [InlineData("")]
    [InlineData("too-short-for-hs256")]
    public void Startup_ShouldFail_WhenTheSigningKeyIsMissingOrShorterThan32Bytes(string secretKey)
    {
        // Arrange
        using WebApplicationFactory<Program> host = WithSettings(("Jwt:SecretKey", secretKey));

        // Act
        OptionsValidationException error = Assert.Throws<OptionsValidationException>(() => host.CreateClient());

        // Assert
        Assert.Contains("Jwt:SecretKey", error.Message, StringComparison.Ordinal);
    }

    // A separate host on the same containers, with some settings changed.
    private WebApplicationFactory<Program> WithSettings(params (string Key, string Value)[] settings) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(settings.Select(setting => new KeyValuePair<string, string?>(setting.Key, setting.Value)))));
}
