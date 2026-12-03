using LeaveManagement.Application.Common.Interfaces;
using LeaveManagement.Domain.Entities;
using LeaveManagement.Domain.Enums;
using LeaveManagement.Domain.ValueObjects;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LeaveManagement.Infrastructure.Persistence;

public static class InitialiserExtensions
{
    public static async Task InitialiseDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var initialiser = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitialiser>();
        var ct = app.Lifetime.ApplicationStopping;

        await initialiser.InitialiseAsync(ct);
        await initialiser.SeedAsync(ct);
    }
}

public sealed class ApplicationDbContextInitialiser
{
    public const string DemoPassword = "Demo123!";

    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ApplicationDbContextInitialiser> _logger;

    public ApplicationDbContextInitialiser(
        ApplicationDbContext context,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider,
        ILogger<ApplicationDbContextInitialiser> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public Task InitialiseAsync(CancellationToken ct) =>
        _context.Database.MigrateAsync(ct);

    public async Task SeedAsync(CancellationToken ct)
    {
        if (await _context.Users.AnyAsync(ct))
        {
            return;
        }

        var alex = User.Create("alex@leavemanagement.dev", "Alex Morgan", _passwordHasher.Hash(DemoPassword));
        var sam = User.Create("sam@leavemanagement.dev", "Sam Rivera", _passwordHasher.Hash(DemoPassword));
        _context.Users.AddRange(alex, sam);

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        AddLeaveRequest(alex.Id, LeaveType.Vacation, today.AddDays(14), today.AddDays(18), "Family trip", today, LeaveStatus.Pending);
        AddLeaveRequest(alex.Id, LeaveType.Vacation, today.AddDays(35), today.AddDays(37), "Winter break", today, LeaveStatus.Approved);
        AddLeaveRequest(alex.Id, LeaveType.Personal, today.AddDays(7), today.AddDays(7), "Moving day", today, LeaveStatus.Rejected);
        AddLeaveRequest(alex.Id, LeaveType.Sick, today.AddDays(3), today.AddDays(3), "Doctor appointment", today, LeaveStatus.Cancelled);
        AddLeaveRequest(sam.Id, LeaveType.Sick, today.AddDays(-10), today.AddDays(-9), "Flu", today, LeaveStatus.Approved);
        AddLeaveRequest(sam.Id, LeaveType.Personal, today.AddDays(21), today.AddDays(21), "Bank errands", today, LeaveStatus.Pending);

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Seeded demo users and leave requests");
    }

    private void AddLeaveRequest(
        Guid userId, LeaveType type, DateOnly start, DateOnly end, string reason, DateOnly today, LeaveStatus status)
    {
        var leaveRequest = LeaveRequest.Create(userId, type, new DateRange(start, end), reason, today);
        _context.LeaveRequests.Add(leaveRequest);

        if (status is LeaveStatus.Cancelled)
        {
            leaveRequest.Cancel();
        }
        else if (status is not LeaveStatus.Pending)
        {
            // Approved and Rejected have no domain method: the approval workflow is out of scope.
            _context.Entry(leaveRequest).Property(r => r.Status).CurrentValue = status;
        }
    }
}
