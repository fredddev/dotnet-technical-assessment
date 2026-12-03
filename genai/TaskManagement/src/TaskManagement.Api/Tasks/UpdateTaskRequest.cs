namespace TaskManagement.Api.Tasks;

// PUT replaces the whole task: a missing status becomes Todo, a missing description or due date becomes null.
public sealed record UpdateTaskRequest(
    string? Title,
    string? Description,
    TaskItemStatus? Status,
    DateOnly? DueDate);
