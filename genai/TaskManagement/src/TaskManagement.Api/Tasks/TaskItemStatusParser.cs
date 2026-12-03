namespace TaskManagement.Api.Tasks;

/// <summary>
/// Turns the status text from a request into a <see cref="TaskItemStatus"/>.
/// An unknown value becomes an undefined enum value, so the entity's own status rule
/// reports it on the "status" field together with any other field errors.
/// </summary>
public static class TaskItemStatusParser
{
    private const TaskItemStatus Unknown = (TaskItemStatus)(-1);

    public static TaskItemStatus? Parse(string? value)
    {
        if (value is null)
        {
            return null;
        }

        // Only exact names (any case): no numbers and no "Todo, Done" combinations.
        foreach (var status in Enum.GetValues<TaskItemStatus>())
        {
            if (string.Equals(status.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                return status;
            }
        }

        return Unknown;
    }
}
