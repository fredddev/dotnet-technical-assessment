using System.Net.Http.Headers;
using LeaveManagement.Application.Common.Interfaces;
using LeaveManagement.Domain.Entities;
using LeaveManagement.Infrastructure.Persistence;
using LeaveManagement.Infrastructure.Persistence.Interceptors;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace LeaveManagement.Leaves.Api.Tests.Integration;

public sealed class LeavesApiFactory : WebApplicationFactory<Program>
{
    // The in-memory database lives as long as this connection stays open.
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public LeavesApiFactory()
    {
        _connection.Open();
    }

    // Creates a new user in the database and returns a client that sends that user's token.
    public async Task<HttpClient> CreateAuthenticatedClientAsync(CancellationToken ct)
    {
        // CreateClient() starts the host first, so the schema already exists below.
        var client = CreateClient();

        using var scope = Services.CreateScope();
        var user = User.Create($"{Guid.NewGuid():N}@test.dev", "Test User", "not-a-real-hash");

        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(ct);

        var token = scope.ServiceProvider.GetRequiredService<IJwtTokenGenerator>().Generate(user);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not Development: no Scalar, and the same settings as in production code paths.
        builder.UseEnvironment("Testing");

        // Settings that only exist in appsettings.Development.json.
        builder.UseSetting("ConnectionStrings:LeaveManagementDb", "unused: replaced by SQLite below");
        builder.UseSetting("Jwt:Issuer", "LeaveManagement.Auth.Api");
        builder.UseSetting("Jwt:Audience", "LeaveManagement");
        builder.UseSetting("Jwt:Key", "test-only-signing-key-0123456789abcdef");
        builder.UseSetting("Jwt:ExpirationMinutes", "60");

        builder.ConfigureTestServices(services =>
        {
            // EF Core 9+ also registers IDbContextOptionsConfiguration<T>: both must go.
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();

            services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
                options
                    .UseSqlite(_connection)
                    .AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>()));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
