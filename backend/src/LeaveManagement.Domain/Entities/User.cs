using LeaveManagement.Domain.Common;

namespace LeaveManagement.Domain.Entities;

public sealed class User : BaseAuditableEntity
{
    private User(string email, string fullName, string passwordHash)
    {
        Email = email;
        FullName = fullName;
        PasswordHash = passwordHash;
    }

    public string Email { get; private set; }

    public string FullName { get; private set; }

    public string PasswordHash { get; private set; }

    public static User Create(string email, string fullName, string passwordHash) =>
        new(email.Trim().ToLowerInvariant(), fullName, passwordHash);
}