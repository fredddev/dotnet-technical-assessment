using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LeaveManagement.Application.LeaveRequests.Dtos;
using LeaveManagement.Domain.Enums;
using Shouldly;

namespace LeaveManagement.Leaves.Api.Tests.Integration;

public class LeaveRequestsApiTests : IClassFixture<LeavesApiFactory>
{
    private const string BaseUrl = "/api/leave-requests";

    // The same JSON contract the frontend uses: camelCase and enums as text.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly LeavesApiFactory _factory;

    public LeaveRequestsApiTests(LeavesApiFactory factory)
    {
        _factory = factory;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Relative dates: vacation and personal leave cannot start in the past.
    private static DateOnly InDays(int days) => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(days);

    private static CreateLeaveRequestRequest VacationRequest() =>
        new(LeaveType.Vacation, InDays(30), InDays(32), "Family trip");

    [Fact]
    public async Task Create_ShouldAcceptAndReturnEnumsAsText()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync(Ct);

        // Act
        var response = await client.PostAsJsonAsync(BaseUrl, VacationRequest(), Json, Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.Content.ReadAsStringAsync(Ct);
        body.ShouldContain("\"type\":\"Vacation\"");
        body.ShouldContain("\"status\":\"Pending\"");
    }

    [Fact]
    public async Task FullCrud_WithToken_ShouldCreateReadUpdateAndCancel()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync(Ct);

        // Act + Assert: create
        var createResponse = await client.PostAsJsonAsync(BaseUrl, VacationRequest(), Json, Ct);
        createResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<LeaveRequestDto>(Json, Ct);
        createResponse.Headers.Location!.AbsolutePath.ShouldBe($"{BaseUrl}/{created!.Id}");

        // Read
        var fetched = await client.GetFromJsonAsync<LeaveRequestDto>($"{BaseUrl}/{created.Id}", Json, Ct);
        fetched.ShouldBe(created);

        // Update
        var update = new UpdateLeaveRequestRequest(LeaveType.Personal, InDays(40), InDays(40), "Moving day");
        var updateResponse = await client.PutAsJsonAsync($"{BaseUrl}/{created.Id}", update, Json, Ct);
        updateResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var updated = await client.GetFromJsonAsync<LeaveRequestDto>($"{BaseUrl}/{created.Id}", Json, Ct);
        updated!.Type.ShouldBe(LeaveType.Personal);
        updated.StartDate.ShouldBe(InDays(40));

        // List with filter
        var pending = await client.GetFromJsonAsync<List<LeaveRequestDto>>($"{BaseUrl}?status=Pending", Json, Ct);
        pending!.ShouldHaveSingleItem().Id.ShouldBe(created.Id);

        // Balance
        var balance = await client.GetFromJsonAsync<LeaveBalanceDto>($"{BaseUrl}/balance", Json, Ct);
        balance!.Allowed.ShouldBe(15);
        balance.Year.ShouldBe(DateTime.UtcNow.Year);

        // Cancel (soft delete)
        var cancelResponse = await client.DeleteAsync($"{BaseUrl}/{created.Id}", Ct);
        cancelResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var cancelled = await client.GetFromJsonAsync<LeaveRequestDto>($"{BaseUrl}/{created.Id}", Json, Ct);
        cancelled!.Status.ShouldBe(LeaveStatus.Cancelled);
    }
}
