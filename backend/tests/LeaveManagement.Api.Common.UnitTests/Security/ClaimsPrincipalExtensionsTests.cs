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

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    public void GetUserId_WithoutAValidSubClaim_ShouldThrowInvalidOperationException(string? sub)
    {
        // Arrange
        var claims = sub is null ? Array.Empty<Claim>() : [new Claim("sub", sub)];
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));

        // Act & Assert
        Should.Throw<InvalidOperationException>(() => user.GetUserId());
    }
}
