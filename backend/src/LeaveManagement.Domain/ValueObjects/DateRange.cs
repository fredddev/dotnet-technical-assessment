namespace LeaveManagement.Domain.ValueObjects
{
    public sealed record DateRange
    {
        public DateRange(DateOnly start, DateOnly end)
        {
            throw new NotImplementedException();
        }

        public DateOnly Start { get; }

        public DateOnly End { get; }
    }
}
