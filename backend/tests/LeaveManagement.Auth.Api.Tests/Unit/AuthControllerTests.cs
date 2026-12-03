using LeaveManagement.Application.Auth;
using LeaveManagement.Application.Auth.Dtos;
using LeaveManagement.Auth.Api.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using Shouldly;

namespace LeaveManagement.Auth.Api.Tests.Unit;

public class AuthControllerTests
{
    private readonly IAuthService _authService = Substitute.For<IAuthService>();
    private readonly AuthController _sut;

    public AuthControllerTests()
    {
        _sut = new AuthController(_authService);
    }

    [Fact]
    public async Task Register_WithValidRequest_ShouldReturn201WithTheUser()
    {
        // Arrange
        var request = new RegisterRequest("Ana Lopez", "ana@example.com", "Secret123!");
        var user = new UserDto(Guid.NewGuid(), "Ana Lopez", "ana@example.com");
        _authService.RegisterAsync(request, Arg.Any<CancellationToken>()).Returns(user);

        // Act
        var result = await _sut.Register(request, TestContext.Current.CancellationToken);

        // Assert
        var created = result.Result.ShouldBeOfType<CreatedAtActionResult>();
        created.StatusCode.ShouldBe(StatusCodes.Status201Created);
        created.ActionName.ShouldBe(nameof(UsersController.Me));
        created.ControllerName.ShouldBe("Users");
        created.Value.ShouldBe(user);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturn200WithTheToken()
    {
        // Arrange
        var request = new LoginRequest("ana@example.com", "Secret123!");
        var response = new AuthResponse("header.payload.signature");
        _authService.LoginAsync(request, Arg.Any<CancellationToken>()).Returns(response);

        // Act
        var result = await _sut.Login(request, TestContext.Current.CancellationToken);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        ok.Value.ShouldBe(response);
    }
}
