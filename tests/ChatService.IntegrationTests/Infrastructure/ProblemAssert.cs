using System.Net;
using System.Text.Json;

namespace ChatService.IntegrationTests.Infrastructure;

internal static class ProblemAssert
{
    /// <summary>Asserts the status and the ProblemDetails "code" extension clients branch on.</summary>
    public static async Task HasCodeAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
    }
}
