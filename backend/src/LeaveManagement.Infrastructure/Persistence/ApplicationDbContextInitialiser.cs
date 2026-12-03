using LeaveManagement.Application.Common.Interfaces;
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

    public Task SeedAsync(CancellationToken ct) =>
        Task.CompletedTask;
}
