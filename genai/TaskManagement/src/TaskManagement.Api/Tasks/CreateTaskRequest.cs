namespace TaskManagement.Api.Tasks;

// All fields are nullable and Status is text, so the entity, not model binding,
// reports a missing title or an unknown status on its own field.
public sealed record CreateTaskRequest(
    string? Title,
    string? Description,
    string? Status,
    DateOnly? DueDate);
