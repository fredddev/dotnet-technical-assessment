using System.Security.Claims;

namespace LeaveManagement.Api.Common.Security;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        throw new NotImplementedException();
}
