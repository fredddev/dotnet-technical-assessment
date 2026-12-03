using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Api.Data;
using TaskManagement.Api.Users;

namespace TaskManagement.Api.Auth;

public sealed class AuthService(
    TaskManagementDbContext db,
    IPasswordHasher<User> passwordHasher,
    JwtTokenIssuer tokenIssuer)
{
    /// <summary>Returns a token, or null when the email is unknown or the password is wrong.</summary>
    public async Task<string?> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : tokenIssuer.Issue(user);
    }
}
