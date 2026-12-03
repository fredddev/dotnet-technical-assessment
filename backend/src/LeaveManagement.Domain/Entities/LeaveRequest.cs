using LeaveManagement.Domain.Common;
using LeaveManagement.Domain.Enums;
using LeaveManagement.Domain.Exceptions;
using LeaveManagement.Domain.ValueObjects;

namespace LeaveManagement.Domain.Entities;

public sealed class LeaveRequest : BaseAuditableEntity
{
    // EF Core: a complex property (Period) cannot be bound through a constructor.
    private LeaveRequest()
    {
        Period = null!;
    }

    private LeaveRequest(Guid userId, LeaveType type, DateRange period, string? reason)
    {
        UserId = userId;
        Type = type;
        Period = period;
        Reason = reason;
        Status = LeaveStatus.Pending;
    }

    public Guid UserId { get; private set; }

    public LeaveType Type { get; private set; }

    public DateRange Period { get; private set; }

    public string? Reason { get; private set; }

    public LeaveStatus Status { get; private set; }

    public static LeaveRequest Create(Guid userId, LeaveType type, DateRange period, string? reason, DateOnly today)
    {
        EnsureStartIsNotInThePast(type, period, today);

        return new LeaveRequest(userId, type, period, reason);
    }

    public void Update(LeaveType type, DateRange period, string? reason, DateOnly today)
    {
        EnsurePending();

        EnsureStartIsNotInThePast(type, period, today);

        Type = type;
        Period = period;
        Reason = reason;
    }

    public void Cancel()
    {
        EnsurePending();

        Status = LeaveStatus.Cancelled;
    }

    private void EnsurePending()
    {
        if (Status is not LeaveStatus.Pending)
        {
            throw new BusinessRuleException("Only pending leave requests can be modified.");
        }
    }

    private static void EnsureStartIsNotInThePast(LeaveType type, DateRange period, DateOnly today)
    {
        if (type is LeaveType.Vacation or LeaveType.Personal && period.Start < today)
        {
            throw new BusinessRuleException("Vacation and personal leave cannot start in the past.");
        }
    }   
}
