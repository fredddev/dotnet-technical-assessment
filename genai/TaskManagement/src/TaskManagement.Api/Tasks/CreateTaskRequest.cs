namespace TaskManagement.Api.Tasks;

// All fields are nullable so the entity, not model binding, reports a missing title.
public sealed record CreateTaskRequest(
    string? Title,
    string? Description,
    TaskItemStatus? Status,
    DateOnly? DueDate);
