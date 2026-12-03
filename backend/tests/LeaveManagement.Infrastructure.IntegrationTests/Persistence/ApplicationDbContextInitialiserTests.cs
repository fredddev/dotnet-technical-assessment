using LeaveManagement.Domain.Enums;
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

    [Fact]
    public async Task SeedAsync_ShouldCreateLeaveRequestsInEveryStatusForBothUsers()
    {
        // Act
        await RunSeedAsync();

        // Assert
        await using var context = CreateContext();
        var statuses = await context.LeaveRequests.Select(r => r.Status).Distinct().ToListAsync(Ct);
        var usersWithRequests = await context.LeaveRequests.Select(r => r.UserId).Distinct().CountAsync(Ct);

        statuses.ShouldBe(
            [LeaveStatus.Pending, LeaveStatus.Approved, LeaveStatus.Rejected, LeaveStatus.Cancelled],
            ignoreOrder: true);
        usersWithRequests.ShouldBe(2);
    }

    [Fact]
    public async Task SeedAsync_WhenRunTwice_ShouldNotDuplicateData()
    {
        // Arrange
        await RunSeedAsync();

        // Act
        await RunSeedAsync();

        // Assert
        await using var context = CreateContext();
        (await context.Users.CountAsync(Ct)).ShouldBe(2);
        (await context.LeaveRequests.CountAsync(Ct)).ShouldBe(6);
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
