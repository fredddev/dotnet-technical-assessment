using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Api.Auth;
using TaskManagement.Api.Tests.Tasks;

namespace TaskManagement.Api.Tests.Auth;

public sealed class TaskManagementApiFactory : WebApplicationFactory<Program>
{
    public const string TestSigningKey = "test-signing-key-that-is-long-enough-for-hs256-0123456789";

    private readonly string _connectionString =
        $"Data Source=tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";

    private SqliteConnection? _keepAlive;

    public bool WithSigningKey { get; init; } = true;

    // Frozen at the real current time: JwtBearer validates token lifetimes against the real clock,
    // so a token issued at a fixed past date would already be expired.
    // Whole seconds, because JWT times have no fractions.
    internal FixedTimeProvider Time { get; } =
        new(DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds()));

    /// <summary>A client logged in as the given seeded user, with the bearer token already set.</summary>
    public async Task<HttpClient> CreateClientForAsync(string email)
    {
        var ct = TestContext.Current.CancellationToken;
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Passw0rd!" }, ct);
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>(ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The in-memory database lives as long as one connection to it stays open.
        // ConfigureWebHost runs again for every WithWebHostBuilder, so only open it once.
        _keepAlive ??= new SqliteConnection(_connectionString);
        if (_keepAlive.State != System.Data.ConnectionState.Open)
        {
            _keepAlive.Open();
        }

        // Not "Development": that environment loads the developer's user-secrets,
        // and the tests must only see the settings they set here.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        if (WithSigningKey)
        {
            builder.UseSetting("Jwt:SigningKey", TestSigningKey);
        }

        builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(Time));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _keepAlive?.Dispose();
        }
    }
}
