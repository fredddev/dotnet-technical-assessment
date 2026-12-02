using LeaveManagement.Domain.Exceptions;
using LeaveManagement.Domain.ValueObjects;
using Shouldly;

namespace LeaveManagement.Domain.UnitTests.ValueObjects;

public class DateRangeTests
{
    [Fact]
    public void Constructor_WhenEndBeforeStart_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var start = new DateOnly(2026, 12, 20);
        var end = new DateOnly(2026, 12, 15);

        // Act
        var act = () => new DateRange(start, end);

        // Assert
        act.ShouldThrow<BusinessRuleException>();
    }

    [Fact]
    public void Constructor_WhenStartEqualsEnd_ShouldCreateSingleDayRange()
    {
        // Arrange
        var day = new DateOnly(2026, 12, 15);

        // Act
        var range = new DateRange(day, day);

        // Assert
        range.Start.ShouldBe(day);
        range.End.ShouldBe(day);
    }
}

