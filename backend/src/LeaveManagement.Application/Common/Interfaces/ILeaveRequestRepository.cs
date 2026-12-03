using LeaveManagement.Domain.Entities;
using LeaveManagement.Domain.Enums;

namespace LeaveManagement.Application.Common.Interfaces;

public interface ILeaveRequestRepository
{
    Task<LeaveRequest?> GetByIdAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<LeaveRequest>> ListByUserAsync(Guid userId, LeaveStatus? status, CancellationToken ct);

    Task<IReadOnlyList<LeaveRequest>> ListActiveByUserAsync(Guid userId, CancellationToken ct);

    Task AddAsync(LeaveRequest leaveRequest, CancellationToken ct);

    Task UpdateAsync(LeaveRequest leaveRequest, CancellationToken ct);
}