using System.Net;
using ChatService.IntegrationTests.Infrastructure;

namespace ChatService.IntegrationTests.Health;

public sealed class HealthTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task GetHealth_ShouldReturnHealthyStatusOnly_WhenPostgresAndMongoAreUp()
    {
        // Arrange
        using HttpClient anonymousClient = factory.CreateClientWithoutCookieJar();

        // Act
        HttpResponseMessage response = await anonymousClient.GetAsync("/health", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
