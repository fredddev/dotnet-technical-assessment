using System.Globalization;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace TaskManagement.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The authenticated user's id, from the token's "sub" claim.</summary>
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var sub = user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("The token has no 'sub' claim.");
        return int.Parse(sub, CultureInfo.InvariantCulture);
    }
}
