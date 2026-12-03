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

    [Fact]
    public async Task ListByUserAsync_ShouldReturnOnlyTheUsersLeaveRequests()
    {
        // Arrange
        var own = await AddLeaveRequestAsync(_owner.Id, new DateOnly(2026, 12, 14));
        await AddLeaveRequestAsync(_otherUser.Id, new DateOnly(2026, 12, 14));
        await using var context = CreateContext();

        // Act
        var result = await new LeaveRequestRepository(context).ListByUserAsync(_owner.Id, status: null, Ct);

        // Assert
        result.Select(r => r.Id).ShouldBe([own.Id]);
    }

    [Fact]
    public async Task ListByUserAsync_WithStatus_ShouldReturnOnlyThatStatus()
    {
        // Arrange
        var pending = await AddLeaveRequestAsync(_owner.Id, new DateOnly(2026, 12, 14));
        await AddLeaveRequestAsync(_owner.Id, new DateOnly(2026, 12, 21), LeaveStatus.Cancelled);
        await using var context = CreateContext();

        // Act
        var result = await new LeaveRequestRepository(context).ListByUserAsync(_owner.Id, LeaveStatus.Pending, Ct);

        // Assert
        result.Select(r => r.Id).ShouldBe([pending.Id]);
    }

    [Fact]
    public async Task ListActiveByUserAsync_ShouldReturnOnlyPendingAndApproved()
    {
        // Arrange
        var pending = await AddLeaveRequestAsync(_owner.Id, new DateOnly(2026, 12, 7));
        var approved = await AddLeaveRequestAsync(_owner.Id, new DateOnly(2026, 12, 14), LeaveStatus.Approved);
        await AddLeaveRequestAsync(_owner.Id, new DateOnly(2026, 12, 21), LeaveStatus.Rejected);
        await AddLeaveRequestAsync(_owner.Id, new DateOnly(2026, 12, 28), LeaveStatus.Cancelled);
        await AddLeaveRequestAsync(_otherUser.Id, new DateOnly(2026, 12, 7));
        await using var context = CreateContext();

        // Act
        var result = await new LeaveRequestRepository(context).ListActiveByUserAsync(_owner.Id, Ct);

        // Assert
        result.Select(r => r.Id).ShouldBe([pending.Id, approved.Id], ignoreOrder: true);
    }

    [Fact]
    public async Task UpdateAsync_ShouldPersistTheChanges()
    {
        // Arrange: same flow as the service, read and then modify with the same context
        var existing = await AddLeaveRequestAsync(_owner.Id, new DateOnly(2026, 12, 14));
        await using (var context = CreateContext())
        {
            var sut = new LeaveRequestRepository(context);
            var leaveRequest = await sut.GetByIdAsync(existing.Id, Ct);
            leaveRequest!.Cancel();

            // Act
            await sut.UpdateAsync(leaveRequest, Ct);
        }

        // Assert
        await using var readContext = CreateContext();
        var result = await new LeaveRequestRepository(readContext).GetByIdAsync(existing.Id, Ct);
        result!.Status.ShouldBe(LeaveStatus.Cancelled);
    }

    // ---------- Helpers ----------

    private async Task<LeaveRequest> AddLeaveRequestAsync(
        Guid userId, DateOnly start, LeaveStatus status = LeaveStatus.Pending)
    {
        var period = new DateRange(start, start.AddDays(1));
        var leaveRequest = LeaveRequest.Create(userId, LeaveType.Vacation, period, null, Today);

        await using var context = CreateContext();
        context.LeaveRequests.Add(leaveRequest);

        // Approved and Rejected have no domain method (approval is out of scope),
        // so the test sets the state directly, as the seed will.
        context.Entry(leaveRequest).Property(r => r.Status).CurrentValue = status;

        await context.SaveChangesAsync(Ct);
        return leaveRequest;
    }
}
