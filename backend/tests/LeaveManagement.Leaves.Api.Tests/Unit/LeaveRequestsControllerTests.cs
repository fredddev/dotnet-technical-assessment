using System.Security.Claims;
using LeaveManagement.Application.LeaveRequests;
using LeaveManagement.Application.LeaveRequests.Dtos;
using LeaveManagement.Domain.Enums;
using LeaveManagement.Leaves.Api.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using Shouldly;

namespace LeaveManagement.Leaves.Api.Tests.Unit;

public class LeaveRequestsControllerTests
{
    private readonly ILeaveRequestService _service = Substitute.For<ILeaveRequestService>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly LeaveRequestsController _sut;

    public LeaveRequestsControllerTests()
    {
        _sut = new LeaveRequestsController(_service)
        {
            // The JWT middleware would build this principal from the token.
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", _userId.ToString())], "Bearer")),
                },
            },
        };
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static LeaveRequestDto SomeLeaveRequest() =>
        new(Guid.NewGuid(), LeaveType.Vacation, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), "Trip", LeaveStatus.Pending);

    [Fact]
    public async Task Create_WithValidRequest_ShouldReturn201PointingToGetById()
    {
        // Arrange
        var request = new CreateLeaveRequestRequest(LeaveType.Vacation, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), "Trip");
        var created = SomeLeaveRequest();
        _service.CreateAsync(_userId, request, Arg.Any<CancellationToken>()).Returns(created);

        // Act
        var result = await _sut.Create(request, Ct);

        // Assert
        var createdResult = result.Result.ShouldBeOfType<CreatedAtActionResult>();
        createdResult.StatusCode.ShouldBe(StatusCodes.Status201Created);
        createdResult.ActionName.ShouldBe(nameof(LeaveRequestsController.GetById));
        createdResult.RouteValues!["id"].ShouldBe(created.Id);
        createdResult.Value.ShouldBe(created);
    }

    [Fact]
    public async Task GetById_WithOwnRequest_ShouldReturn200WithTheRequest()
    {
        // Arrange
        var leaveRequest = SomeLeaveRequest();
        _service.GetByIdAsync(_userId, leaveRequest.Id, Arg.Any<CancellationToken>()).Returns(leaveRequest);

        // Act
        var result = await _sut.GetById(leaveRequest.Id, Ct);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        ok.Value.ShouldBe(leaveRequest);
    }

    [Fact]
    public async Task List_WithStatusFilter_ShouldReturn200WithTheUsersRequests()
    {
        // Arrange
        IReadOnlyList<LeaveRequestDto> leaveRequests = [SomeLeaveRequest(), SomeLeaveRequest()];
        _service.ListAsync(_userId, LeaveStatus.Pending, Arg.Any<CancellationToken>()).Returns(leaveRequests);

        // Act
        var result = await _sut.List(LeaveStatus.Pending, Ct);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        ok.Value.ShouldBe(leaveRequests);
    }

    [Fact]
    public async Task GetBalance_ShouldReturn200WithTheUsersBalance()
    {
        // Arrange
        var balance = new LeaveBalanceDto(2027, 15, 5, 10);
        _service.GetBalanceAsync(_userId, Arg.Any<CancellationToken>()).Returns(balance);

        // Act
        var result = await _sut.GetBalance(Ct);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        ok.Value.ShouldBe(balance);
    }

    [Fact]
    public async Task Update_WithValidRequest_ShouldReturn204AndUpdateForTheUser()
    {
        // Arrange
        var id = Guid.NewGuid();
        var request = new UpdateLeaveRequestRequest(LeaveType.Personal, new DateOnly(2027, 4, 1), new DateOnly(2027, 4, 1), null);

        // Act
        var result = await _sut.Update(id, request, Ct);

        // Assert
        result.ShouldBeOfType<NoContentResult>().StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        await _service.Received(1).UpdateAsync(_userId, id, request, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cancel_ShouldReturn204AndCancelForTheUser()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        var result = await _sut.Cancel(id, Ct);

        // Assert
        result.ShouldBeOfType<NoContentResult>().StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        await _service.Received(1).CancelAsync(_userId, id, Arg.Any<CancellationToken>());
    }
}
