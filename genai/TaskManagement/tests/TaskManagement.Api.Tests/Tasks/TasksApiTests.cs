using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Api.Auth;
using TaskManagement.Api.Data;
using TaskManagement.Api.Tests.Auth;

namespace TaskManagement.Api.Tests.Tasks;

public sealed class TasksApiTests(TaskManagementApiFactory factory) : IClassFixture<TaskManagementApiFactory>
{
    private const string TasksUrl = "/api/tasks";
    private const int AliceId = 1;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private DateOnly Today => DateOnly.FromDateTime(factory.Time.GetUtcNow().UtcDateTime);

    private async Task<HttpClient> ClientForAsync(string email)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Passw0rd!" }, Ct);
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>(Ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        return client;
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Ct);

    [Fact]
    public async Task Create_ValidTask_Returns201WithLocationAndBody()
    {
        var alice = await ClientForAsync("alice@example.com");
        var dueDate = Today.AddDays(2);

        var response = await alice.PostAsJsonAsync(TasksUrl, new
        {
            title = "Buy milk",
            description = "Two litres",
            status = "InProgress",
            dueDate = dueDate.ToString("yyyy-MM-dd"),
        }, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var task = await ReadJsonAsync(response);
        var id = task.GetProperty("id").GetInt32();
        Assert.True(id > 0);
        Assert.Equal("Buy milk", task.GetProperty("title").GetString());
        Assert.Equal("Two litres", task.GetProperty("description").GetString());
        Assert.Equal("InProgress", task.GetProperty("status").GetString());
        Assert.Equal(dueDate.ToString("yyyy-MM-dd"), task.GetProperty("dueDate").GetString());
        Assert.False(task.TryGetProperty("userId", out _));
        Assert.NotNull(response.Headers.Location);
        Assert.EndsWith($"{TasksUrl}/{id}", response.Headers.Location.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Create_ThenGet_ReturnsSameTask()
    {
        var alice = await ClientForAsync("alice@example.com");
        var created = await alice.PostAsJsonAsync(TasksUrl, new { title = "Call mum" }, Ct);

        var response = await alice.GetAsync(created.Headers.Location, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal((await ReadJsonAsync(created)).GetRawText(), (await ReadJsonAsync(response)).GetRawText());
    }

    [Fact]
    public async Task Create_ValidTask_BelongsToCaller()
    {
        var alice = await ClientForAsync("alice@example.com");

        var created = await alice.PostAsJsonAsync(TasksUrl, new { title = "Mine" }, Ct);
        var id = (await ReadJsonAsync(created)).GetProperty("id").GetInt32();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskManagementDbContext>();
        var task = await db.Tasks.SingleAsync(t => t.Id == id, Ct);
        Assert.Equal(AliceId, task.UserId);
    }

    [Theory]
    [InlineData("title", "", null, 0)]
    [InlineData("title", "201", null, 0)]
    [InlineData("description", "Buy milk", "1001", 0)]
    [InlineData("dueDate", "Buy milk", null, -1)]
    public async Task Create_InvalidField_Returns400WithFieldError(
        string field, string title, string? description, int dueInDays)
    {
        var alice = await ClientForAsync("alice@example.com");
        var body = new
        {
            title = title == "201" ? new string('a', 201) : title,
            description = description == "1001" ? new string('a', 1001) : description,
            dueDate = dueInDays == 0 ? null : Today.AddDays(dueInDays).ToString("yyyy-MM-dd"),
        };

        var response = await alice.PostAsJsonAsync(TasksUrl, body, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.NotNull(problem);
        Assert.Equal([field], problem.Errors.Keys);
    }

    [Fact]
    public async Task Get_UnknownId_Returns404()
    {
        var alice = await ClientForAsync("alice@example.com");

        var response = await alice.GetAsync($"{TasksUrl}/999999", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_OtherUsersTask_Returns404()
    {
        var alice = await ClientForAsync("alice@example.com");
        var bob = await ClientForAsync("bob@example.com");
        var created = await alice.PostAsJsonAsync(TasksUrl, new { title = "Alice's secret" }, Ct);

        var response = await bob.GetAsync(created.Headers.Location, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_NoToken_Returns401()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync(TasksUrl, new { title = "Buy milk" }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_NoToken_Returns401()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync($"{TasksUrl}/1", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
