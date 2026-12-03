using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Api.Tests.Auth;

namespace TaskManagement.Api.Tests.Tasks;

public sealed class UpdateTaskTests(TaskManagementApiFactory factory) : IClassFixture<TaskManagementApiFactory>
{
    private const string TasksUrl = "/api/tasks";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static DateOnly TodayOf(TaskManagementApiFactory apiFactory) =>
        DateOnly.FromDateTime(apiFactory.Time.GetUtcNow().UtcDateTime);

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd");

    private static async Task<Uri> CreateAsync(HttpClient client, object body)
    {
        var response = await client.PostAsJsonAsync(TasksUrl, body, Ct);
        response.EnsureSuccessStatusCode();
        return response.Headers.Location!;
    }

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, Uri location)
    {
        var response = await client.GetAsync(location, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    [Fact]
    public async Task Update_ValidData_Returns204AndGetReturnsNewValues()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");
        var location = await CreateAsync(alice, new { title = "Buy milk" });
        var newDueDate = TodayOf(factory).AddDays(4);

        var response = await alice.PutAsJsonAsync(location, new
        {
            title = "Buy oat milk",
            description = "Brand X",
            status = "Done",
            dueDate = Iso(newDueDate),
        }, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var task = await GetJsonAsync(alice, location);
        Assert.Equal("Buy oat milk", task.GetProperty("title").GetString());
        Assert.Equal("Brand X", task.GetProperty("description").GetString());
        Assert.Equal("Done", task.GetProperty("status").GetString());
        Assert.Equal(Iso(newDueDate), task.GetProperty("dueDate").GetString());
    }

    [Theory]
    [InlineData("title", "", 3)]
    [InlineData("dueDate", "Buy milk", -1)]
    public async Task Update_InvalidField_Returns400WithFieldError(string field, string title, int dueInDays)
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");
        var today = TodayOf(factory);
        var location = await CreateAsync(alice, new { title = "Buy milk", dueDate = Iso(today.AddDays(3)) });

        var response = await alice.PutAsJsonAsync(location, new { title, dueDate = Iso(today.AddDays(dueInDays)) }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.NotNull(problem);
        Assert.Equal([field], problem.Errors.Keys);
    }

    [Fact]
    public async Task Update_UnchangedPastDueDate_Returns204()
    {
        // Own factory: moving the clock would break logins in the shared one.
        using var ownFactory = new TaskManagementApiFactory();
        var alice = await ownFactory.CreateClientForAsync("alice@example.com");
        var today = TodayOf(ownFactory);
        var location = await CreateAsync(alice, new { title = "Pay rent", dueDate = Iso(today) });
        ownFactory.Time.Advance(TimeSpan.FromDays(5));

        var response = await alice.PutAsJsonAsync(location, new { title = "Pay rent (late)", dueDate = Iso(today) }, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var task = await GetJsonAsync(alice, location);
        Assert.Equal("Pay rent (late)", task.GetProperty("title").GetString());
        Assert.Equal(Iso(today), task.GetProperty("dueDate").GetString());
    }

    [Fact]
    public async Task Update_OtherUsersTask_Returns404AndTaskUnchanged()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");
        var bob = await factory.CreateClientForAsync("bob@example.com");
        var location = await CreateAsync(alice, new { title = "Alice's task", status = "InProgress" });

        var response = await bob.PutAsJsonAsync(location, new { title = "Hacked by Bob", status = "Done" }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var task = await GetJsonAsync(alice, location);
        Assert.Equal("Alice's task", task.GetProperty("title").GetString());
        Assert.Equal("InProgress", task.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Update_UnknownId_Returns404()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");

        var response = await alice.PutAsJsonAsync($"{TasksUrl}/999999", new { title = "Nothing" }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_NoToken_Returns401()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.PutAsJsonAsync($"{TasksUrl}/1", new { title = "Nothing" }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
