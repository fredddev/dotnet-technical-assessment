using System.Globalization;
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

    [Fact]
    public void Equals_WithSameDates_ShouldBeEqual()
    {
        // Arrange
        var first = new DateRange(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 11));
        var second = new DateRange(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 11));

        // Act & Assert
        first.ShouldBe(second);
    }


    [Theory]
    [InlineData("2026-12-07", "2026-12-11", 5)]  // Monday to Friday
    [InlineData("2026-12-12", "2026-12-13", 0)]  // Saturday and Sunday
    [InlineData("2026-12-11", "2026-12-14", 2)]  // Friday to Monday (spans the weekend)
    [InlineData("2026-12-07", "2026-12-07", 1)]  // a single business day
    [InlineData("2026-12-07", "2026-12-20", 10)] // two full weeks
    public void BusinessDays_ForRange_ShouldCountWeekdaysOnly(string start, string end, int expected)
    {
        // Arrange
        var range = Range(start, end);

        // Act
        var businessDays = range.BusinessDays();

        // Assert
        businessDays.ShouldBe(expected);
    }

    [Theory]
    [InlineData("2026-12-01", "2026-12-05", "2026-12-03", "2026-12-08", true)]  // partial overlap
    [InlineData("2026-12-01", "2026-12-05", "2026-12-05", "2026-12-10", true)]  // share the last/first day
    [InlineData("2026-12-01", "2026-12-05", "2026-12-06", "2026-12-10", false)] // adjacent
    [InlineData("2026-12-01", "2026-12-10", "2026-12-03", "2026-12-04", true)]  // one inside the other
    [InlineData("2026-12-01", "2026-12-05", "2026-12-01", "2026-12-05", true)]  // identical
    [InlineData("2026-12-01", "2026-12-05", "2026-12-10", "2026-12-12", false)] // separate
    public void Overlaps_WithVariousRanges_ShouldReturnExpected(
        string firstStart, string firstEnd, string secondStart, string secondEnd, bool expected)
    {
        // Arrange
        var first = Range(firstStart, firstEnd);
        var second = Range(secondStart, secondEnd);

        // Act
        var firstOverlapsSecond = first.Overlaps(second);
        var secondOverlapsFirst = second.Overlaps(first);

        // Assert
        firstOverlapsSecond.ShouldBe(expected);
        secondOverlapsFirst.ShouldBe(expected);
    }

    private static DateRange Range(string start, string end) =>
        new(Parse(start), Parse(end));

    private static DateOnly Parse(string value) =>
        DateOnly.Parse(value, CultureInfo.InvariantCulture);
}

