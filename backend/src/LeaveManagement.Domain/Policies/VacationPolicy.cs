using LeaveManagement.Domain.Entities;
using LeaveManagement.Domain.Enums;

namespace LeaveManagement.Domain.Policies;

public static class VacationPolicy
{
    public const int AnnualBusinessDays = 15;

    public static int UsedDays(IEnumerable<LeaveRequest> requests, int year) =>
        requests
            .Where(r => r.Type is LeaveType.Vacation)
            .Where(r => r.Status is LeaveStatus.Pending or LeaveStatus.Approved)
            .Where(r => r.Period.Start.Year == year)
            .Sum(r => r.Period.BusinessDays());
}