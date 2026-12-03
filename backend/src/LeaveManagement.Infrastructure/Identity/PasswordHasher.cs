using LeaveManagement.Application.Common.Interfaces;

namespace LeaveManagement.Infrastructure.Identity;

public sealed class PasswordHasher : IPasswordHasher
{
    public string Hash(string password) =>
        throw new NotImplementedException();

    public bool Verify(string passwordHash, string password) =>
        throw new NotImplementedException();
}
