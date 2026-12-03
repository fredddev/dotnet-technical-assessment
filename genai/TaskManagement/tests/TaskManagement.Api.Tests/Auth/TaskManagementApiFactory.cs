using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Api.Tests.Tasks;

namespace TaskManagement.Api.Tests.Auth;

public sealed class TaskManagementApiFactory : WebApplicationFactory<Program>
{
    public const string TestSigningKey = "test-signing-key-that-is-long-enough-for-hs256-0123456789";

    private readonly string _connectionString =
        $"Data Source=tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";

    private SqliteConnection? _keepAlive;

    public bool WithSigningKey { get; init; } = true;

    internal FixedTimeProvider Time { get; } =
        new(new DateTimeOffset(2026, 6, 15, 10, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The in-memory database lives as long as one connection to it stays open.
        _keepAlive ??= new SqliteConnection(_connectionString);
        _keepAlive.Open();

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
