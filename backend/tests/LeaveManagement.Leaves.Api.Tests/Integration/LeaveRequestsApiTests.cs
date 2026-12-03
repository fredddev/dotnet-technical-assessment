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
}
