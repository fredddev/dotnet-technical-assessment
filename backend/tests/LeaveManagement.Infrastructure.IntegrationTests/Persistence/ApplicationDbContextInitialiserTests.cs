using LeaveManagement.Infrastructure.Identity;
using LeaveManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace LeaveManagement.Infrastructure.IntegrationTests.Persistence;

public class ApplicationDbContextInitialiserTests : SqliteTestBase
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public async Task SeedAsync_ShouldCreateTheDemoUsersWithTheDemoPassword()
    {
        // Act
        await RunSeedAsync();

        // Assert
        await using var context = CreateContext();
        var users = await context.Users.OrderBy(u => u.Email).ToListAsync(Ct);

        users.Select(u => u.Email).ShouldBe(["alex@leavemanagement.dev", "sam@leavemanagement.dev"]);
        users.ShouldAllBe(u => _hasher.Verify(u.PasswordHash, ApplicationDbContextInitialiser.DemoPassword));
    }

    // ---------- Helpers ----------

    private async Task RunSeedAsync()
    {
        await using var context = CreateContext();
        var initialiser = new ApplicationDbContextInitialiser(
            context, _hasher, Time, NullLogger<ApplicationDbContextInitialiser>.Instance);

        await initialiser.SeedAsync(Ct);
    }
}
