using System.Security.Claims;
using LeaveManagement.Api.Common.Security;
using Shouldly;

namespace LeaveManagement.Api.Common.UnitTests.Security;

public class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void GetUserId_WithSubClaim_ShouldReturnTheUserId()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", userId.ToString())], "Bearer"));

        // Act
        var result = user.GetUserId();

        // Assert
        result.ShouldBe(userId);
    }
}
