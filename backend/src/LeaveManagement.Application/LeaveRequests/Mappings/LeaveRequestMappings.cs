using LeaveManagement.Application.LeaveRequests.Dtos;
using LeaveManagement.Domain.Entities;

namespace LeaveManagement.Application.LeaveRequests.Mappings;

public static class LeaveRequestMappings
{
    public static LeaveRequestDto ToDto(this LeaveRequest leaveRequest) =>
        new(
            leaveRequest.Id,
            leaveRequest.Type,
            leaveRequest.Period.Start,
            leaveRequest.Period.End,
            leaveRequest.Reason,
            leaveRequest.Status);
}
