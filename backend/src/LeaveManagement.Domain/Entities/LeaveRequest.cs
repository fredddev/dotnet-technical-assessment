using LeaveManagement.Domain.Common;
using LeaveManagement.Domain.Enums;
using LeaveManagement.Domain.ValueObjects;

namespace LeaveManagement.Domain.Entities;

public sealed class LeaveRequest : BaseEntity
{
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

    public static LeaveRequest Create(Guid userId, LeaveType type, DateRange period, string? reason, DateOnly today) =>
        new(userId, type, period, reason);
}
