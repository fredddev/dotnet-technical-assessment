using LeaveManagement.Domain.Entities;

namespace LeaveManagement.Domain.Policies;

public static class VacationPolicy
{
    public static int UsedDays(IEnumerable<LeaveRequest> requests, int year) =>
        requests.Sum(r => r.Period.BusinessDays());
}