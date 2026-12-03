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
            TaskItemStatusParser.Parse(request.Status),
            request.DueDate,
            timeProvider);

        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);
        return TaskResponse.From(task);
    }

    /// <summary>The user's tasks, in creation order.</summary>
    public async Task<IReadOnlyList<TaskResponse>> ListAsync(int userId, CancellationToken cancellationToken)
    {
        var tasks = await db.Tasks
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.Id)
            .ToListAsync(cancellationToken);

        return tasks.Select(TaskResponse.From).ToList();
    }

    /// <summary>Replaces the task's fields. Returns false if the task doesn't exist or belongs to another user.</summary>
    public async Task<bool> UpdateAsync(int userId, int id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.SingleOrDefaultAsync(t => t.Id == id && t.UserId == userId, cancellationToken);
        if (task is null)
        {
            return false;
        }

        task.Update(
            request.Title ?? string.Empty,
            request.Description,
            TaskItemStatusParser.Parse(request.Status),
            request.DueDate,
            timeProvider);

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Soft-deletes the task. Returns false if the task doesn't exist, is already deleted or belongs to another user.</summary>
    public async Task<bool> DeleteAsync(int userId, int id, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.SingleOrDefaultAsync(t => t.Id == id && t.UserId == userId, cancellationToken);
        if (task is null)
        {
            return false;
        }

        task.Delete(timeProvider);
        await db.SaveChangesAsync(cancellationToken);
        return true;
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
