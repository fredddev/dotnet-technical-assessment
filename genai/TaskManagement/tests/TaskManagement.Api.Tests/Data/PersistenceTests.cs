using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Api.Data;
using TaskManagement.Api.Tasks;
using TaskManagement.Api.Tests.Tasks;
using TaskManagement.Api.Users;

namespace TaskManagement.Api.Tests.Data;

public sealed class PersistenceTests : IAsyncLifetime
{
    private const string DemoPassword = "Passw0rd!";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var db = NewContext();
        await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    private TaskManagementDbContext NewContext() =>
        new(new DbContextOptionsBuilder<TaskManagementDbContext>().UseSqlite(_connection).Options);

    [Fact]
    public async Task SaveChanges_NewTask_ReadBackKeepsAllFields()
    {
        var ct = TestContext.Current.CancellationToken;
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 6, 15, 10, 0, 0, TimeSpan.Zero));
        var dueDate = new DateOnly(2026, 6, 20);

        int aliceId;
        int taskId;
        await using (var db = NewContext())
        {
            aliceId = (await db.Users.SingleAsync(u => u.Email == "alice@example.com", ct)).Id;
            var task = TaskItem.Create(aliceId, "Buy milk", "Two litres", TaskItemStatus.InProgress, dueDate, time);
            db.Tasks.Add(task);
            await db.SaveChangesAsync(ct);
            taskId = task.Id;
        }

        await using (var db = NewContext())
        {
            var saved = await db.Tasks.SingleAsync(t => t.Id == taskId, ct);

            Assert.True(saved.Id > 0);
            Assert.Equal("Buy milk", saved.Title);
            Assert.Equal("Two litres", saved.Description);
            Assert.Equal(TaskItemStatus.InProgress, saved.Status);
            Assert.Equal(dueDate, saved.DueDate);
            Assert.Equal(aliceId, saved.UserId);
        }
    }

    [Fact]
    public async Task EnsureCreated_NewDatabase_SeedsAliceAndBob()
    {
        await using var db = NewContext();

        var emails = await db.Users.Select(u => u.Email).OrderBy(e => e).ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["alice@example.com", "bob@example.com"], emails);
    }

    [Fact]
    public async Task EnsureCreated_NewDatabase_StoresPasswordsHashed()
    {
        await using var db = NewContext();
        var hasher = new PasswordHasher<User>();

        var users = await db.Users.ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, users.Count);
        Assert.All(users, user =>
        {
            Assert.NotEqual(DemoPassword, user.PasswordHash);
            Assert.NotEqual(
                PasswordVerificationResult.Failed,
                hasher.VerifyHashedPassword(user, user.PasswordHash, DemoPassword));
        });
    }
}
