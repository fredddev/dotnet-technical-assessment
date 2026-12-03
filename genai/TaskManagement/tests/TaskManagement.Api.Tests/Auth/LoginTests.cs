using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.IdentityModel.JsonWebTokens;
using TaskManagement.Api.Auth;

namespace TaskManagement.Api.Tests.Auth;

public sealed class LoginTests(TaskManagementApiFactory factory) : IClassFixture<TaskManagementApiFactory>
{
    private const string LoginUrl = "/api/auth/login";
    private const string DemoPassword = "Passw0rd!";

    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> PostLoginAsync(object body) =>
        _client.PostAsJsonAsync(LoginUrl, body, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokenWithUserIdAndOneHourExpiry()
    {
        var response = await PostLoginAsync(new { email = "alice@example.com", password = DemoPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(body);

        var token = new JsonWebTokenHandler().ReadJsonWebToken(body.AccessToken);
        Assert.Equal("1", token.Subject);
        Assert.Equal(factory.Time.GetUtcNow().AddHours(1).UtcDateTime, token.ValidTo);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var response = await PostLoginAsync(new { email = "alice@example.com", password = "wrong" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_UnknownEmail_Returns401()
    {
        var response = await PostLoginAsync(new { email = "nobody@example.com", password = DemoPassword });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPasswordAndUnknownEmail_ReturnSameResponse()
    {
        var ct = TestContext.Current.CancellationToken;

        var wrongPassword = await PostLoginAsync(new { email = "alice@example.com", password = "wrong" });
        var unknownEmail = await PostLoginAsync(new { email = "nobody@example.com", password = "wrong" });

        Assert.Equal(wrongPassword.StatusCode, unknownEmail.StatusCode);
        Assert.Equal(wrongPassword.Content.Headers.ContentType, unknownEmail.Content.Headers.ContentType);
        Assert.Equal(await ReadWithoutTraceIdAsync(wrongPassword, ct), await ReadWithoutTraceIdAsync(unknownEmail, ct));
    }

    // Every ProblemDetails carries a traceId that is unique per request, so it is left out of the comparison.
    private static async Task<string> ReadWithoutTraceIdAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))!.AsObject();
        json.Remove("traceId");
        return json.ToJsonString();
    }

    [Fact]
    public async Task Login_EmptyBody_Returns400()
    {
        using var content = new StringContent("", System.Text.Encoding.UTF8, "application/json");

        var response = await _client.PostAsync(LoginUrl, content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("", DemoPassword)]
    [InlineData("alice@example.com", "")]
    public async Task Login_EmptyEmailOrPassword_Returns400(string email, string password)
    {
        var response = await PostLoginAsync(new { email, password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public void Startup_MissingSigningKey_Throws()
    {
        using var factoryWithoutKey = new TaskManagementApiFactory { WithSigningKey = false };

        Assert.ThrowsAny<Exception>(() => factoryWithoutKey.CreateClient());
    }
}
