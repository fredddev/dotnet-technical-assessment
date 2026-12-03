namespace TaskManagement.Api.Tasks;

public sealed class TaskValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("The task is not valid.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
