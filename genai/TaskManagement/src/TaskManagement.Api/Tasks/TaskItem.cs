namespace TaskManagement.Api.Tasks;

public sealed class TaskItem
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 1000;

    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public TaskItemStatus Status { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public int UserId { get; private set; }

    /// <summary>When the task was deleted (soft delete); null while it is active.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    private TaskItem()
    {
    }

    public static TaskItem Create(
        int userId,
        string title,
        string? description,
        TaskItemStatus? status,
        DateOnly? dueDate,
        TimeProvider timeProvider)
    {
        var finalStatus = status ?? TaskItemStatus.Todo;
        Validate(title, description, finalStatus, dueDate, previousDueDate: null, timeProvider);

        return new TaskItem
        {
            UserId = userId,
            Title = title,
            Description = description,
            Status = finalStatus,
            DueDate = dueDate,
        };
    }

    public void Update(
        string title,
        string? description,
        TaskItemStatus? status,
        DateOnly? dueDate,
        TimeProvider timeProvider)
    {
        var finalStatus = status ?? TaskItemStatus.Todo;
        Validate(title, description, finalStatus, dueDate, previousDueDate: DueDate, timeProvider);

        Title = title;
        Description = description;
        Status = finalStatus;
        DueDate = dueDate;
    }

    public void Delete(TimeProvider timeProvider)
    {
        DeletedAt = timeProvider.GetUtcNow();
    }

    private static void Validate(
        string title,
        string? description,
        TaskItemStatus status,
        DateOnly? dueDate,
        DateOnly? previousDueDate,
        TimeProvider timeProvider)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(title))
        {
            errors["title"] = ["The title is required."];
        }
        else if (title.Length > TitleMaxLength)
        {
            errors["title"] = [$"The title must be at most {TitleMaxLength} characters."];
        }

        if (description is not null && description.Length > DescriptionMaxLength)
        {
            errors["description"] = [$"The description must be at most {DescriptionMaxLength} characters."];
        }

        if (!Enum.IsDefined(status))
        {
            errors["status"] = ["The status must be Todo, InProgress or Done."];
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        if (dueDate is { } due && due < today && due != previousDueDate)
        {
            errors["dueDate"] = ["The due date cannot be in the past."];
        }

        if (errors.Count > 0)
        {
            throw new TaskValidationException(errors);
        }
    }
}
