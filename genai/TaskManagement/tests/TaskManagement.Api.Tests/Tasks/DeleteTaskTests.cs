using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Api.Data;
using TaskManagement.Api.Tests.Auth;

namespace TaskManagement.Api.Tests.Tasks;

public sealed class DeleteTaskTests(TaskManagementApiFactory factory) : IClassFixture<TaskManagementApiFactory>
{
    private const string TasksUrl = "/api/tasks";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<Uri> CreateAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync(TasksUrl, new { title }, Ct);
        response.EnsureSuccessStatusCode();
        return response.Headers.Location!;
    }

    private static int IdOf(Uri location) => int.Parse(location.Segments[^1]);

    [Fact]
    public async Task Delete_OwnTask_Returns204AndGetReturns404()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");
        var location = await CreateAsync(alice, "Old task");

        var response = await alice.DeleteAsync(location, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.GetAsync(location, Ct)).StatusCode);
    }

    [Fact]
    public async Task Delete_OwnTask_KeepsRowWithDeletedAt()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");
        var location = await CreateAsync(alice, "Soft deleted");

        await alice.DeleteAsync(location, Ct);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskManagementDbContext>();
        var id = IdOf(location);
        var row = await db.Tasks.IgnoreQueryFilters().SingleAsync(t => t.Id == id, Ct);
        Assert.Equal(factory.Time.GetUtcNow(), row.DeletedAt);
    }

    [Fact]
    public async Task Delete_OwnTask_NoLongerListed()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");
        var location = await CreateAsync(alice, "Listed then deleted");

        await alice.DeleteAsync(location, Ct);

        var tasks = await alice.GetFromJsonAsync<JsonElement[]>(TasksUrl, Ct);
        Assert.DoesNotContain(tasks!, t => t.GetProperty("id").GetInt32() == IdOf(location));
    }

    [Fact]
    public async Task Delete_AlreadyDeletedTask_Returns404()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");
        var location = await CreateAsync(alice, "Deleted twice");
        await alice.DeleteAsync(location, Ct);

        var response = await alice.DeleteAsync(location, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_DeletedTask_Returns404()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");
        var location = await CreateAsync(alice, "Deleted");
        await alice.DeleteAsync(location, Ct);

        var response = await alice.PutAsJsonAsync(location, new { title = "Back from the dead" }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_OtherUsersTask_Returns404AndTaskStillExists()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");
        var bob = await factory.CreateClientForAsync("bob@example.com");
        var location = await CreateAsync(alice, "Alice keeps this");

        var response = await bob.DeleteAsync(location, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await alice.GetAsync(location, Ct)).StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownId_Returns404()
    {
        var alice = await factory.CreateClientForAsync("alice@example.com");

        var response = await alice.DeleteAsync($"{TasksUrl}/999999", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_NoToken_Returns401()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.DeleteAsync($"{TasksUrl}/1", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
