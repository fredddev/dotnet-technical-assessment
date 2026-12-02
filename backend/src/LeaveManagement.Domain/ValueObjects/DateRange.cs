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
    
    public int BusinessDays() => throw new NotImplementedException();
}
