using LeaveManagement.Application.Common.Interfaces;
using LeaveManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace LeaveManagement.Infrastructure.Identity;

public sealed class PasswordHasher : IPasswordHasher
{
    // Only the algorithm (PBKDF2) is used: no Identity tables, no UserManager.
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password) =>
        _hasher.HashPassword(null!, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(null!, passwordHash, password) != PasswordVerificationResult.Failed;
}
