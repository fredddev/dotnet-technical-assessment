using LeaveManagement.Api.Common.Security;
using LeaveManagement.Application.LeaveRequests;
using LeaveManagement.Application.LeaveRequests.Dtos;
using LeaveManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeaveManagement.Leaves.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/leave-requests")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class LeaveRequestsController : ControllerBase
{
    private readonly ILeaveRequestService _service;

    public LeaveRequestsController(ILeaveRequestService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<LeaveRequestDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestDto>>> List([FromQuery] LeaveStatus? status, CancellationToken ct)
    {
        var leaveRequests = await _service.ListAsync(User.GetUserId(), status, ct);
        return Ok(leaveRequests);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<LeaveRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeaveRequestDto>> GetById(Guid id, CancellationToken ct)
    {
        var leaveRequest = await _service.GetByIdAsync(User.GetUserId(), id, ct);
        return Ok(leaveRequest);
    }

    [HttpGet("balance")]
    [ProducesResponseType<LeaveBalanceDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LeaveBalanceDto>> GetBalance(CancellationToken ct)
    {
        var balance = await _service.GetBalanceAsync(User.GetUserId(), ct);
        return Ok(balance);
    }

    [HttpPost]
    [ProducesResponseType<LeaveRequestDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<LeaveRequestDto>> Create(CreateLeaveRequestRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(User.GetUserId(), request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(Guid id, UpdateLeaveRequestRequest request, CancellationToken ct)
    {
        await _service.UpdateAsync(User.GetUserId(), id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _service.CancelAsync(User.GetUserId(), id, ct);
        return NoContent();
    }
}
