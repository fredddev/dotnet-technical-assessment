using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Api.Tests.Auth;

namespace TaskManagement.Api.Tests;

public sealed class ErrorResponseTests(TaskManagementApiFactory factory) : IClassFixture<TaskManagementApiFactory>
{
    private const string TasksUrl = "/api/tasks";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<JsonElement> AssertProblemDetailsAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        return problem;
    }

    [Fact]
    public async Task NoToken_Returns401ProblemDetails()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync(TasksUrl, Ct);

        await AssertProblemDetailsAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task MissingTask_Returns404ProblemDetails()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");

        var response = await alice.GetAsync($"{TasksUrl}/999999", Ct);

        await AssertProblemDetailsAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UnknownRoute_Returns404ProblemDetails()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");

        var response = await alice.GetAsync("/api/does-not-exist", Ct);

        await AssertProblemDetailsAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task MalformedJson_Returns400ProblemDetails()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");
        using var content = new StringContent("{ \"title\": ", Encoding.UTF8, "application/json");

        var response = await alice.PostAsync(TasksUrl, content, Ct);

        await AssertProblemDetailsAsync(response, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    public async Task UnknownStatus_Returns400WithStatusError(string method)
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");
        var created = await alice.PostAsJsonAsync(TasksUrl, new { title = "Buy milk" }, Ct);
        created.EnsureSuccessStatusCode();
        var url = method == "POST" ? TasksUrl : created.Headers.Location!.ToString();
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = JsonContent.Create(new { title = "Buy milk", status = "Finished" }),
        };

        var response = await alice.SendAsync(request, Ct);

        var problem = await AssertProblemDetailsAsync(response, HttpStatusCode.BadRequest);
        var errorKeys = problem.GetProperty("errors").EnumerateObject().Select(e => e.Name);
        Assert.Equal(["status"], errorKeys);
    }

    [Fact]
    public async Task UnhandledException_Returns500ProblemDetailsWithoutStackTrace()
    {
        // Development on purpose: not even there may the exception details leak.
        using var failingFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new ThrowingTimeProvider()));
        });
        var client = failingFactory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new { email = "alice@example.com", password = "Passw0rd!" }, Ct);

        await AssertProblemDetailsAsync(response, HttpStatusCode.InternalServerError);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain(ThrowingTimeProvider.Message, body);
        Assert.DoesNotContain("   at ", body);
        Assert.DoesNotContain("stack", body, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class ThrowingTimeProvider : TimeProvider
    {
        public const string Message = "internal clock failure detail";

        public override DateTimeOffset GetUtcNow() => throw new InvalidOperationException(Message);
    }
}
