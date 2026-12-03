using System.Security.Claims;
using LeaveManagement.Application.Auth;
using LeaveManagement.Application.Auth.Dtos;
using LeaveManagement.Auth.Api.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using Shouldly;

namespace LeaveManagement.Auth.Api.Tests.Unit;

public class UsersControllerTests
{
    private readonly IAuthService _authService = Substitute.For<IAuthService>();
    private readonly UsersController _sut;

    public UsersControllerTests()
    {
        _sut = new UsersController(_authService);
    }

    [Fact]
    public async Task Me_WithAuthenticatedUser_ShouldReturn200WithTheUser()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new UserDto(userId, "Ana Lopez", "ana@example.com");
        _authService.GetUserAsync(userId, Arg.Any<CancellationToken>()).Returns(user);

        // The JWT middleware would build this principal from the token.
        _sut.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", userId.ToString())], "Bearer")),
            },
        };

        // Act
        var result = await _sut.Me(TestContext.Current.CancellationToken);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        ok.Value.ShouldBe(user);
    }
}
