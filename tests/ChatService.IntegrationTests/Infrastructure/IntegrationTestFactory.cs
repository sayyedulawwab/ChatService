using System.Data.Common;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using ChatService.API.Controllers.Auth;
using ChatService.API.Hubs;
using ChatService.Infrastructure;
using ChatService.Infrastructure.Auth;
using ChatService.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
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

    public const string CsrfHeaderName = "X-CSRF";

    private const string SelectorScheme = "TestOrCookie";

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

    /// <summary>
    /// Registers a new user through the API. Its client signs in through the test scheme, so the test
    /// doesn't depend on login; tests about auth sign in for real with <see cref="LoginAsync"/>.
    /// </summary>
    public async Task<TestUser> CreateUserAsync(string name)
    {
        string email = $"{name.Replace(' ', '.')}@example.com";

        using HttpClient anonymous = CreateClientWithoutCookieJar();
        HttpResponseMessage register = await anonymous.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest(name, email, Password));
        register.EnsureSuccessStatusCode();
        Guid id = (await register.Content.ReadFromJsonAsync<API.Controllers.IdResponse>())!.Id;

        return new TestUser(id, name, email, CreateClientForUser(id, name));
    }

    /// <summary>A client signed in as the user through the test scheme.</summary>
    public HttpClient CreateClientForUser(Guid userId, string name)
    {
        HttpClient client = CreateClientWithoutCookieJar();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthenticationHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.UserIdHeaderName, userId.ToString());
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.UserNameHeaderName, name);

        return client;
    }

    /// <summary>Signs the user in for real; the response sets both auth cookies.</summary>
    public async Task<HttpResponseMessage> LoginAsync(TestUser user)
    {
        using HttpClient client = CreateClientWithoutCookieJar();

        return await client.PostAsJsonAsync("/api/v1/auth/login", new LoginUserRequest(user.Email, Password));
    }

    // A client that sends exactly the auth cookies given here, the way a browser would send them.
    // Use it to present a specific token, for example one that was already rotated.
    public HttpClient CreateClientWithCookies(string? accessToken = null, string? refreshToken = null)
    {
        HttpClient client = CreateClientWithoutCookieJar();

        string? cookies = CookieHeader(accessToken, refreshToken);

        if (cookies is not null)
        {
            client.DefaultRequestHeaders.Add("Cookie", cookies);
        }

        return client;
    }

    public HttpClient CreateClientWithoutCookieJar()
    {
        return CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = ClientOptions.BaseAddress,
            HandleCookies = false
        });
    }

    /// <summary>A hub connection over WebSockets signed in as the user through the test scheme.</summary>
    public HubConnection CreateHubConnection(TestUser user)
    {
        return CreateHubConnection(headers =>
        {
            headers.Authorization = TestAuthenticationHandler.AuthenticationScheme;
            headers[TestAuthenticationHandler.UserIdHeaderName] = user.Id.ToString();
            headers[TestAuthenticationHandler.UserNameHeaderName] = user.Name;
        });
    }

    /// <summary>A hub connection whose WebSocket handshake carries this access token cookie, as a browser's does.</summary>
    public HubConnection CreateHubConnection(string? accessToken)
    {
        return CreateHubConnection(headers =>
        {
            string? cookies = CookieHeader(accessToken, refreshToken: null);

            if (cookies is not null)
            {
                headers.Cookie = cookies;
            }
        });
    }

    // Negotiation is skipped, so the WebSocket handshake alone authenticates the connection.
    private HubConnection CreateHubConnection(Action<IHeaderDictionary> setHeaders)
    {
        return new HubConnectionBuilder()
            .WithUrl(new Uri(Server.BaseAddress, ChatHub.Path), options =>
            {
                options.Transports = HttpTransportType.WebSockets;
                options.SkipNegotiation = true;
                options.WebSocketFactory = (context, cancellationToken) =>
                {
                    WebSocketClient client = Server.CreateWebSocketClient();
                    client.ConfigureRequest = request => setHeaders(request.Headers);

                    return new ValueTask<System.Net.WebSockets.WebSocket>(client.ConnectAsync(context.Uri, cancellationToken));
                };
            })
            .Build();
    }

    private static string? CookieHeader(string? accessToken, string? refreshToken)
    {
        List<string> cookies = [];

        if (accessToken is not null)
        {
            cookies.Add($"{AuthCookieNames.AccessToken}={accessToken}");
        }

        if (refreshToken is not null)
        {
            cookies.Add($"{AuthCookieNames.RefreshToken}={refreshToken}");
        }

        return cookies.Count > 0 ? string.Join("; ", cookies) : null;
    }

    // Every test client sends the CSRF header a browser frontend sends. CsrfHeaderTests removes it.
    protected override void ConfigureClient(HttpClient client)
    {
        ArgumentNullException.ThrowIfNull(client);

        base.ConfigureClient(client);

        client.DefaultRequestHeaders.Add(CsrfHeaderName, "1");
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

        builder.ConfigureServices(services =>
        {
            // A request with "Authorization: Test" signs in through TestAuthenticationHandler. Any other
            // request goes through the app's real JWT handler (the access token cookie), so a test can
            // send a real token, a bad token or none at all.
            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(TestAuthenticationHandler.AuthenticationScheme, _ => { })
                .AddPolicyScheme(SelectorScheme, SelectorScheme, options =>
                    options.ForwardDefaultSelector = context =>
                        context.Request.Headers.Authorization.ToString() == TestAuthenticationHandler.AuthenticationScheme
                            ? TestAuthenticationHandler.AuthenticationScheme
                            : JwtBearerDefaults.AuthenticationScheme);

            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultScheme = SelectorScheme;
                options.DefaultAuthenticateScheme = SelectorScheme;
                options.DefaultChallengeScheme = SelectorScheme;
            });
        });
    }
}
