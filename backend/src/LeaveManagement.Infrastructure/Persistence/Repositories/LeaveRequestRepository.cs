using LeaveManagement.Application.Common.Interfaces;
using LeaveManagement.Domain.Entities;
using LeaveManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Infrastructure.Persistence.Repositories;

public sealed class LeaveRequestRepository : ILeaveRequestRepository
{
    private readonly ApplicationDbContext _context;

    public LeaveRequestRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<LeaveRequest?> GetByIdAsync(Guid id, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<LeaveRequest>> ListByUserAsync(Guid userId, LeaveStatus? status, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<LeaveRequest>> ListActiveByUserAsync(Guid userId, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task AddAsync(LeaveRequest leaveRequest, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task UpdateAsync(LeaveRequest leaveRequest, CancellationToken ct) =>
        throw new NotImplementedException();
}
