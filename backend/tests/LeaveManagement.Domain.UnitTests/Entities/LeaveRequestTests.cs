using LeaveManagement.Domain.Entities;
using LeaveManagement.Domain.Enums;
using LeaveManagement.Domain.Exceptions;
using LeaveManagement.Domain.ValueObjects;
using Shouldly;

namespace LeaveManagement.Domain.UnitTests.Entities;

public class LeaveRequestTests
{
    // Fixed "today" so every date rule is deterministic.
    private static readonly DateOnly Today = new(2026, 12, 2);

    [Theory]
    [InlineData(LeaveType.Vacation)]
    [InlineData(LeaveType.Personal)]
    public void Create_WhenStartIsInThePast_ShouldThrowBusinessRuleException(LeaveType type)
    {
        // Arrange
        var period = December(1, 4); // starts yesterday

        // Act
        var act = () => LeaveRequest.Create(Guid.NewGuid(), type, period, null, Today);

        // Assert
        act.ShouldThrow<BusinessRuleException>();
    }

    [Fact]
    public void Create_WhenSickStartsInThePast_ShouldCreateRequest()
    {
        // Arrange
        var period = December(1, 2); // started yesterday

        // Act
        var request = LeaveRequest.Create(Guid.NewGuid(), LeaveType.Sick, period, null, Today);

        // Assert
        request.Period.ShouldBe(period);
        request.Status.ShouldBe(LeaveStatus.Pending);
    }

    [Fact]
    public void Create_WhenVacationStartsToday_ShouldCreateRequest()
    {
        // Arrange
        var period = December(2, 4); // starts today

        // Act
        var request = LeaveRequest.Create(Guid.NewGuid(), LeaveType.Vacation, period, null, Today);

        // Assert
        request.Period.Start.ShouldBe(Today);
    }

    [Fact]
    public void Create_WithValidData_ShouldCreatePendingRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var period = December(14, 18);

        // Act
        var request = LeaveRequest.Create(userId, LeaveType.Vacation, period, "Family trip", Today);

        // Assert
        request.Id.ShouldNotBe(Guid.Empty);
        request.UserId.ShouldBe(userId);
        request.Type.ShouldBe(LeaveType.Vacation);
        request.Period.ShouldBe(period);
        request.Reason.ShouldBe("Family trip");
        request.Status.ShouldBe(LeaveStatus.Pending);
    }

    [Fact]
    public void Cancel_WhenPending_ShouldSetStatusToCancelled()
    {
        // Arrange
        var request = CreatePendingVacation();

        // Act
        request.Cancel();

        // Assert
        request.Status.ShouldBe(LeaveStatus.Cancelled);
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var request = CreatePendingVacation();
        request.Cancel();

        // Act
        var act = () => request.Cancel();

        // Assert
        act.ShouldThrow<BusinessRuleException>();
    }

    [Fact]
    public void Update_WhenPending_ShouldReplaceValues()
    {
        // Arrange
        var request = CreatePendingVacation();
        var newPeriod = December(21, 23);

        // Act
        request.Update(LeaveType.Personal, newPeriod, "Moving house", Today);

        // Assert
        request.Type.ShouldBe(LeaveType.Personal);
        request.Period.ShouldBe(newPeriod);
        request.Reason.ShouldBe("Moving house");
        request.Status.ShouldBe(LeaveStatus.Pending); // editing does not change the status
    }

    [Fact]
    public void Update_WhenVacationStartsInThePast_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var request = CreatePendingVacation();

        // Act
        var act = () => request.Update(LeaveType.Vacation, December(1, 4), null, Today);

        // Assert
        act.ShouldThrow<BusinessRuleException>();
    }

    [Fact]
    public void Update_WhenCancelled_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var request = CreatePendingVacation();
        request.Cancel();

        // Act
        var act = () => request.Update(LeaveType.Vacation, December(21, 23), null, Today);

        // Assert
        act.ShouldThrow<BusinessRuleException>();
    }

    private static LeaveRequest CreatePendingVacation() =>
        LeaveRequest.Create(Guid.NewGuid(), LeaveType.Vacation, December(14, 18), null, Today);

    // Builds a range inside December 2026 to keep the test data short.
    private static DateRange December(int startDay, int endDay) =>
        new(new DateOnly(2026, 12, startDay), new DateOnly(2026, 12, endDay));
}
