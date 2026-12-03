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

    public async Task<IReadOnlyList<LeaveRequest>> ListByUserAsync(Guid userId, LeaveStatus? status, CancellationToken ct)
    {
        var query = _context.LeaveRequests.AsNoTracking().Where(r => r.UserId == userId);

        if (status is not null)
        {
            query = query.Where(r => r.Status == status);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<LeaveRequest>> ListActiveByUserAsync(Guid userId, CancellationToken ct) =>
        await _context.LeaveRequests
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .Where(r => r.Status == LeaveStatus.Pending || r.Status == LeaveStatus.Approved)
            .ToListAsync(ct);

    public async Task AddAsync(LeaveRequest leaveRequest, CancellationToken ct)
    {
        _context.LeaveRequests.Add(leaveRequest);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(LeaveRequest leaveRequest, CancellationToken ct)
    {
        _context.LeaveRequests.Update(leaveRequest);
        await _context.SaveChangesAsync(ct);
    }
}
