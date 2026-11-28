using System.Data.Common;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using ChatService.API.Controllers.Auth;
using ChatService.Application.Users;
using ChatService.Infrastructure;
using ChatService.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Npgsql;
using Respawn;
using Testcontainers.MongoDb;
using Testcontainers.PostgreSql;

namespace ChatService.IntegrationTests.Infrastructure;

public sealed class IntegrationTestFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // The password every test user registers with.
    public const string Password = "password1";

    // The same images compose.yml runs.
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18.7")
        .WithDatabase("chat")
        .WithUsername("chat")
        .WithPassword("chat")
        .Build();

    private readonly MongoDbContainer _mongo = new MongoDbBuilder("mongo:9.0.8").Build();

    private DbConnection _connection = default!;
    private Respawner _respawner = default!;

    public IntegrationTestFactory()
    {
        // The refresh-token cookie is Secure, and the clients' cookie jar only sends Secure cookies over https.
        ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _mongo.StartAsync());

        // Development startup already migrated and seeded; the migration here only makes sure.
        await using (AsyncServiceScope scope = Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
        }

        _connection = new NpgsqlConnection(_postgres.GetConnectionString());
        await _connection.OpenAsync();

        _respawner = await Respawner.CreateAsync(_connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            TablesToIgnore = ["__EFMigrationsHistory"]
        });
    }

    /// <summary>Empties both databases. Every test starts with it, so the dev seed and other tests' data never leak in.</summary>
    public async Task ResetDatabasesAsync()
    {
        await _respawner.ResetAsync(_connection);

        // Delete the documents, not the collections: the indexes the app created at startup must stay.
        MongoDbContext mongo = Services.GetRequiredService<MongoDbContext>();
        await mongo.Conversations.DeleteManyAsync(FilterDefinition<Domain.Conversations.Conversation>.Empty);
        await mongo.Messages.DeleteManyAsync(FilterDefinition<Domain.Conversations.Message>.Empty);
    }

    /// <summary>Registers and signs in a new user through the API, the way the browser client does.</summary>
    public async Task<TestUser> CreateUserAsync(string name)
    {
        HttpClient client = CreateClient();
        string email = $"{name.Replace(' ', '.')}@example.com";

        HttpResponseMessage register = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest(name, email, Password));
        register.EnsureSuccessStatusCode();
        Guid id = (await register.Content.ReadFromJsonAsync<API.Controllers.IdResponse>())!.Id;

        HttpResponseMessage login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginUserRequest(email, Password));
        login.EnsureSuccessStatusCode();
        string accessToken = (await login.Content.ReadFromJsonAsync<AccessTokenResponse>())!.AccessToken;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        return new TestUser(id, name, email, accessToken, client);
    }

    /// <summary>
    /// A hub connection over WebSockets that sends the token as the access_token query parameter, as browsers must.
    /// Negotiation is skipped, so only the query-string path authenticates the connection.
    /// </summary>
    public HubConnection CreateHubConnection(string? accessToken)
    {
        return new HubConnectionBuilder()
            .WithUrl(new Uri(Server.BaseAddress, "/chat"), options =>
            {
                options.Transports = HttpTransportType.WebSockets;
                options.SkipNegotiation = true;
                // The .NET client would send the token as a header; browsers can't, so put it in the query string as they do.
                options.WebSocketFactory = (context, cancellationToken) =>
                {
                    Uri uri = accessToken is null
                        ? context.Uri
                        : new UriBuilder(context.Uri) { Query = $"access_token={Uri.EscapeDataString(accessToken)}" }.Uri;

                    return new ValueTask<System.Net.WebSockets.WebSocket>(Server.CreateWebSocketClient().ConnectAsync(uri, cancellationToken));
                };
            })
            .Build();
    }

    public async Task<TResult> ExecuteScopeAsync<TResult>(Func<IServiceProvider, Task<TResult>> action)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();

        return await action(scope.ServiceProvider);
    }

    public override async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        await _postgres.DisposeAsync();
        await _mongo.DisposeAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = _postgres.GetConnectionString(),
                ["MongoDatabaseOptions:ConnectionString"] = _mongo.GetConnectionString(),
                ["MongoDatabaseOptions:DatabaseName"] = "chat-tests",
                // A new random signing key for every run: no key is committed anywhere.
                ["Jwt:SecretKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)),
                // The lowest accepted bcrypt cost, so the many logins in these tests stay fast.
                ["PasswordHashing:WorkFactor"] = "10",
                // High enough that the many auth calls in these tests are never throttled.
                ["RateLimiting:Credentials:PermitLimit"] = "100000",
                ["RateLimiting:Tokens:PermitLimit"] = "100000"
            }));
    }
}
