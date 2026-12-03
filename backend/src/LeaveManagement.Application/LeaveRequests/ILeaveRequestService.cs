using LeaveManagement.Application.LeaveRequests.Dtos;
using LeaveManagement.Domain.Enums;

namespace LeaveManagement.Application.LeaveRequests;

public interface ILeaveRequestService
{
    Task<LeaveRequestDto> CreateAsync(Guid userId, CreateLeaveRequestRequest request, CancellationToken ct);

    Task<LeaveRequestDto> GetByIdAsync(Guid userId, Guid id, CancellationToken ct);

    Task<IReadOnlyList<LeaveRequestDto>> ListAsync(Guid userId, LeaveStatus? status, CancellationToken ct);

    Task<LeaveBalanceDto> GetBalanceAsync(Guid userId, CancellationToken ct);

    Task UpdateAsync(Guid userId, Guid id, UpdateLeaveRequestRequest request, CancellationToken ct);

    Task CancelAsync(Guid userId, Guid id, CancellationToken ct);
}
