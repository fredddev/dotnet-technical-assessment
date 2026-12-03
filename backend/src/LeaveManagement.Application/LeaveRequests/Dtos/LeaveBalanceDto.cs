namespace LeaveManagement.Application.LeaveRequests.Dtos;

public sealed record LeaveBalanceDto(int Year, int Allowed, int Used, int Remaining);
