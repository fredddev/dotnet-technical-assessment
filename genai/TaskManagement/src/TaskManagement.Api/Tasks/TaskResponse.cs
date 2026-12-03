namespace TaskManagement.Api.Tasks;

public sealed record TaskResponse(
    int Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateOnly? DueDate)
{
    public static TaskResponse From(TaskItem task) =>
        new(task.Id, task.Title, task.Description, task.Status, task.DueDate);
}
