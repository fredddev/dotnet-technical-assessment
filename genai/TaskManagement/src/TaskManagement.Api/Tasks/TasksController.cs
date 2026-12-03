using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Api.Auth;

namespace TaskManagement.Api.Tasks;

[ApiController]
[Authorize]
[Route("api/tasks")]
public sealed class TasksController(TaskService taskService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<TaskResponse>> Create(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await taskService.CreateAsync(User.GetUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TaskResponse>>> List(CancellationToken cancellationToken)
    {
        return Ok(await taskService.ListAsync(User.GetUserId(), cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var task = await taskService.GetAsync(User.GetUserId(), id, cancellationToken);
        if (task is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Task not found.");
        }

        return Ok(task);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var updated = await taskService.UpdateAsync(User.GetUserId(), id, request, cancellationToken);
        if (!updated)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Task not found.");
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await taskService.DeleteAsync(User.GetUserId(), id, cancellationToken);
        if (!deleted)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Task not found.");
        }

        return NoContent();
    }
}
