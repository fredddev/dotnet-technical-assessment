using System.Security.Claims;

namespace LeaveManagement.Api.Common.Security;

public static class ClaimsPrincipalExtensions
{
    // The JWT bearer handler keeps the claim names as issued (MapInboundClaims = false).
    private const string SubjectClaim = "sub";

    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(SubjectClaim), out var userId)
            ? userId
            : throw new InvalidOperationException("The token does not contain a valid 'sub' claim.");
}
