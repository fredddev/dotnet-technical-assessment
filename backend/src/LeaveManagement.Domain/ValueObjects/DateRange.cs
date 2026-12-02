using LeaveManagement.Domain.Exceptions;

namespace LeaveManagement.Domain.ValueObjects;

public sealed record DateRange
{
    public DateRange(DateOnly start, DateOnly end)
    {
        if (end < start)
        {
            throw new BusinessRuleException("The end date cannot be before the start date.");
        }

        Start = start;
        End = end;
    }

    public DateOnly Start { get; }

    public DateOnly End { get; }

    public bool Overlaps(DateRange other) => Start <= other.End && other.Start <= End;
    
    public int BusinessDays()
    {
        var count = 0;

        for (var day = Start; day <= End; day = day.AddDays(1))
        {
            if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            {
                count++;
            }
        }

        return count;
    }
}
