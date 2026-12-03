using LeaveManagement.Domain.Entities;
using LeaveManagement.Domain.Enums;

namespace LeaveManagement.Domain.Policies;

public static class VacationPolicy
{
    public static int UsedDays(IEnumerable<LeaveRequest> requests, int year) =>
    requests
        .Where(r => r.Type is LeaveType.Vacation)
        .Sum(r => r.Period.BusinessDays());
}