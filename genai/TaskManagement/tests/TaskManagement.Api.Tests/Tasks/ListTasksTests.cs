using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TaskManagement.Api.Auth;
using TaskManagement.Api.Tests.Auth;

namespace TaskManagement.Api.Tests.Tasks;

public sealed class ListTasksTests(TaskManagementApiFactory factory) : IClassFixture<TaskManagementApiFactory>
{
    private const string TasksUrl = "/api/tasks";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<HttpClient> ClientForAsync(TaskManagementApiFactory apiFactory, string email)
    {
        var client = apiFactory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Passw0rd!" }, Ct);
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>(Ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        return client;
    }

    private static async Task CreateAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync(TasksUrl, new { title }, Ct);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<string[]> ListTitlesAsync(HttpClient client)
    {
        var response = await client.GetAsync(TasksUrl, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tasks = await response.Content.ReadFromJsonAsync<JsonElement[]>(Ct);
        return tasks!.Select(t => t.GetProperty("title").GetString()!).ToArray();
    }

    [Fact]
    public async Task List_TasksOfBothUsers_EachSeesOnlyOwn()
    {
        var alice = await ClientForAsync(factory, "alice@example.com");
        var bob = await ClientForAsync(factory, "bob@example.com");
        await CreateAsync(alice, "Alice 1");
        await CreateAsync(bob, "Bob 1");
        await CreateAsync(alice, "Alice 2");

        Assert.Equal(["Alice 1", "Alice 2"], await ListTitlesAsync(alice));
        Assert.Equal(["Bob 1"], await ListTitlesAsync(bob));
    }

    [Fact]
    public async Task List_NoTasks_ReturnsEmptyArray()
    {
        using var emptyFactory = new TaskManagementApiFactory();
        var alice = await ClientForAsync(emptyFactory, "alice@example.com");

        var response = await alice.GetAsync(TasksUrl, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("[]", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task List_NoToken_Returns401()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync(TasksUrl, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
