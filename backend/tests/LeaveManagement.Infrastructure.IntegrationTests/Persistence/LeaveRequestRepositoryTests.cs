using LeaveManagement.Domain.Entities;
using LeaveManagement.Domain.Enums;
using LeaveManagement.Domain.ValueObjects;
using LeaveManagement.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace LeaveManagement.Infrastructure.IntegrationTests.Persistence;

public class LeaveRequestRepositoryTests : SqliteTestBase
{
    private static readonly DateOnly Today = new(2026, 12, 1);

    private readonly User _owner = User.Create("ana@example.com", "Ana Perez", "hashed-password");
    private readonly User _otherUser = User.Create("bob@example.com", "Bob Smith", "hashed-password");

    public LeaveRequestRepositoryTests()
    {
        // Every leave request belongs to an existing user (foreign key).
        using var context = CreateContext();
        context.Users.AddRange(_owner, _otherUser);
        context.SaveChanges();
    }

    [Fact]
    public async Task AddAsync_ThenGetByIdAsync_ShouldReturnTheSavedLeaveRequest()
    {
        // Arrange
        var period = new DateRange(new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 18));
        var leaveRequest = LeaveRequest.Create(_owner.Id, LeaveType.Vacation, period, "Family trip", Today);

        // Act
        await using (var context = CreateContext())
        {
            await new LeaveRequestRepository(context).AddAsync(leaveRequest, Ct);
        }

        await using var readContext = CreateContext();
        var result = await new LeaveRequestRepository(readContext).GetByIdAsync(leaveRequest.Id, Ct);

        // Assert
        result.ShouldNotBeNull();
        result.UserId.ShouldBe(_owner.Id);
        result.Type.ShouldBe(LeaveType.Vacation);
        result.Period.ShouldBe(period);
        result.Reason.ShouldBe("Family trip");
        result.Status.ShouldBe(LeaveStatus.Pending);
    }

    [Fact]
    public async Task AddAsync_ShouldStoreTypeAndStatusAsText()
    {
        // Arrange
        var period = new DateRange(new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 18));
        var leaveRequest = LeaveRequest.Create(_owner.Id, LeaveType.Vacation, period, null, Today);
        await using var context = CreateContext();

        // Act
        await new LeaveRequestRepository(context).AddAsync(leaveRequest, Ct);

        // Assert
        var type = await context.Database
            .SqlQuery<string>($"SELECT type AS \"Value\" FROM leave_requests")
            .SingleAsync(Ct);
        var status = await context.Database
            .SqlQuery<string>($"SELECT status AS \"Value\" FROM leave_requests")
            .SingleAsync(Ct);

        type.ShouldBe("Vacation");
        status.ShouldBe("Pending");
    }
}
