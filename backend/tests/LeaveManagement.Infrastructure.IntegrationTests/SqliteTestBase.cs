using LeaveManagement.Infrastructure.Persistence;
using LeaveManagement.Infrastructure.Persistence.Interceptors;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace LeaveManagement.Infrastructure.IntegrationTests;

public abstract class SqliteTestBase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected SqliteTestBase()
    {
        // The in-memory database lives as long as this connection stays open.
        _connection.Open();

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    protected FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(new AuditableEntityInterceptor(Time))
            .Options;

        return new ApplicationDbContext(options);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}
