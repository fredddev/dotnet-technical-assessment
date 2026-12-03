using LeaveManagement.Domain.Enums;

namespace LeaveManagement.Application.LeaveRequests.Dtos;

public sealed record CreateLeaveRequestRequest(LeaveType Type, DateOnly StartDate, DateOnly EndDate, string? Reason);