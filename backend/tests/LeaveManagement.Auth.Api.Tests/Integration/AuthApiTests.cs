using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LeaveManagement.Application.Auth.Dtos;
using Microsoft.AspNetCore.Mvc;
using Shouldly;

namespace LeaveManagement.Auth.Api.Tests.Integration;

public class AuthApiTests : IClassFixture<AuthApiFactory>
{
    private const string Password = "Secret123!";

    private readonly HttpClient _client;

    public AuthApiTests(AuthApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Every test registers its own user, so tests never depend on each other's data.
    private static string UniqueEmail() => $"{Guid.NewGuid():N}@test.dev";

    private Task<HttpResponseMessage> RegisterAsync(string email, string password = Password) =>
        _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Ana Lopez", email, password), Ct);

    private Task<HttpResponseMessage> LoginAsync(string email, string password = Password) =>
        _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Ct);

    [Fact]
    public async Task Register_ThenLogin_ShouldReturnToken()
    {
        // Arrange
        var email = UniqueEmail();

        // Act
        var registerResponse = await RegisterAsync(email);
        var loginResponse = await LoginAsync(email);

        // Assert
        registerResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        registerResponse.Headers.Location!.AbsolutePath.ShouldBe("/api/users/me");
        var user = await registerResponse.Content.ReadFromJsonAsync<UserDto>(Ct);
        user!.Email.ShouldBe(email);

        loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>(Ct);
        auth!.AccessToken.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Register_WithExistingEmail_ShouldReturn409()
    {
        // Arrange
        var email = UniqueEmail();
        await RegisterAsync(email);

        // Act
        var response = await RegisterAsync(email);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Login_WithWrongPassword_ShouldReturn401()
    {
        // Arrange
        var email = UniqueEmail();
        await RegisterAsync(email);

        // Act
        var response = await LoginAsync(email, "WrongPassword1!");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Me_WithoutToken_ShouldReturn401()
    {
        // Act
        var response = await _client.GetAsync("/api/users/me", Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Me_WithToken_ShouldReturn200()
    {
        // Arrange
        var email = UniqueEmail();
        await RegisterAsync(email);
        var auth = await (await LoginAsync(email)).Content.ReadFromJsonAsync<AuthResponse>(Ct);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        // Act
        var response = await _client.SendAsync(request, Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var user = await response.Content.ReadFromJsonAsync<UserDto>(Ct);
        user!.Email.ShouldBe(email);
    }

    [Fact]
    public async Task Register_WithInvalidBody_ShouldReturn400WithFieldErrors()
    {
        // Arrange: non-empty values, so the FluentValidation rules (not model binding) reject them.
        var request = new RegisterRequest("Ana Lopez", "not-an-email", "123");

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", request, Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        problem!.Errors.ShouldContainKey("Email");
        problem.Errors.ShouldContainKey("Password");
    }

    [Fact]
    public async Task Health_ShouldReturn200()
    {
        // Act
        var response = await _client.GetAsync("/health", Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("Healthy");
    }
}
