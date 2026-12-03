using LeaveManagement.Domain.Entities;
using LeaveManagement.Domain.Enums;
using LeaveManagement.Domain.Policies;
using LeaveManagement.Domain.ValueObjects;
using Shouldly;

namespace LeaveManagement.Domain.UnitTests.Policies;

public class VacationPolicyTests
{
    // Fixed "today" so every request can be created deterministically.
    private static readonly DateOnly Today = new(2026, 12, 2);

    [Fact]
    public void UsedDays_WithPendingVacations_ShouldSumBusinessDays()
    {
        // Arrange
        LeaveRequest[] requests =
        [
            Request(LeaveType.Vacation, Dec(7), Dec(11)),  // 5 business days
            Request(LeaveType.Vacation, Dec(14), Dec(15)), // 2 business days
        ];

        // Act
        var used = VacationPolicy.UsedDays(requests, 2026);

        // Assert
        used.ShouldBe(7);
    }

    [Theory]
    [InlineData(LeaveType.Sick)]
    [InlineData(LeaveType.Personal)]
    public void UsedDays_ShouldIgnoreNonVacationRequests(LeaveType otherType)
    {
        // Arrange
        LeaveRequest[] requests =
        [
            Request(LeaveType.Vacation, Dec(7), Dec(11)), // 5 business days
            Request(otherType, Dec(14), Dec(18)),         // must not count
        ];

        // Act
        var used = VacationPolicy.UsedDays(requests, 2026);

        // Assert
        used.ShouldBe(5);
    }

    [Fact]
    public void UsedDays_ShouldIgnoreCancelledRequests()
    {
        // Arrange
        var cancelled = Request(LeaveType.Vacation, Dec(14), Dec(18));
        cancelled.Cancel();

        LeaveRequest[] requests =
        [
            Request(LeaveType.Vacation, Dec(7), Dec(11)), // 5 business days, pending
            cancelled,                                    // must not count
        ];

        // Act
        var used = VacationPolicy.UsedDays(requests, 2026);

        // Assert
        used.ShouldBe(5);
    }

    [Fact]
    public void UsedDays_ShouldIgnoreRequestsStartingInAnotherYear()
    {
        // Arrange
        LeaveRequest[] requests =
        [
            Request(LeaveType.Vacation, Dec(7), Dec(11)),                                 // 5 business days in 2026
            Request(LeaveType.Vacation, new DateOnly(2027, 1, 11), new DateOnly(2027, 1, 15)), // belongs to 2027
        ];

        // Act
        var used = VacationPolicy.UsedDays(requests, 2026);

        // Assert
        used.ShouldBe(5);
    }

    private static DateOnly Dec(int day) => new(2026, 12, day);

    private static LeaveRequest Request(LeaveType type, DateOnly start, DateOnly end) =>
        LeaveRequest.Create(Guid.NewGuid(), type, new DateRange(start, end), null, Today);
}
