using Microsoft.EntityFrameworkCore;
using TaskManagement.Api.Data;

namespace TaskManagement.Api.Tasks;

public sealed class TaskService(TaskManagementDbContext db, TimeProvider timeProvider)
{
    public async Task<TaskResponse> CreateAsync(int userId, CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = TaskItem.Create(
            userId,
            request.Title ?? string.Empty,
            request.Description,
            request.Status,
            request.DueDate,
            timeProvider);

        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);
        return TaskResponse.From(task);
    }

    /// <summary>Returns the task only if it belongs to the user; otherwise null.</summary>
    public async Task<TaskResponse?> GetAsync(int userId, int id, CancellationToken cancellationToken)
    {
        var task = await db.Tasks
            .AsNoTracking()
            .SingleOrDefaultAsync(t => t.Id == id && t.UserId == userId, cancellationToken);

        return task is null ? null : TaskResponse.From(task);
    }
}
