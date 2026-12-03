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
        _context.LeaveRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<LeaveRequest>> ListByUserAsync(Guid userId, LeaveStatus? status, CancellationToken ct) =>
        await _context.LeaveRequests
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .ToListAsync(ct);

    public Task<IReadOnlyList<LeaveRequest>> ListActiveByUserAsync(Guid userId, CancellationToken ct) =>
        throw new NotImplementedException();

    public async Task AddAsync(LeaveRequest leaveRequest, CancellationToken ct)
    {
        _context.LeaveRequests.Add(leaveRequest);
        await _context.SaveChangesAsync(ct);
    }

    public Task UpdateAsync(LeaveRequest leaveRequest, CancellationToken ct) =>
        throw new NotImplementedException();
}
