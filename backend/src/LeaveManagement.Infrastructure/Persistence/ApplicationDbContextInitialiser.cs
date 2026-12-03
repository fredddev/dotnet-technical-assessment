using LeaveManagement.Application.Common.Interfaces;
using LeaveManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LeaveManagement.Infrastructure.Persistence;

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
        var alex = User.Create("alex@leavemanagement.dev", "Alex Morgan", _passwordHasher.Hash(DemoPassword));
        var sam = User.Create("sam@leavemanagement.dev", "Sam Rivera", _passwordHasher.Hash(DemoPassword));
        _context.Users.AddRange(alex, sam);

        await _context.SaveChangesAsync(ct);
    }
}
