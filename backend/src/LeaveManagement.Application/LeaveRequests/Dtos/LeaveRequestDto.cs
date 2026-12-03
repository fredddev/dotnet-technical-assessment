using LeaveManagement.Domain.Enums;

namespace LeaveManagement.Application.LeaveRequests.Dtos;

public sealed record LeaveRequestDto(
    Guid Id,
    LeaveType Type,
    DateOnly StartDate,
    DateOnly EndDate,
    string? Reason,
    LeaveStatus Status);
