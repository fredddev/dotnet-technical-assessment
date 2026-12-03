using TaskManagement.Api.Tasks;

namespace TaskManagement.Api.Tests.Tasks;

public class TaskItemTests
{
    private const int UserId = 1;
    private static readonly DateOnly Today = new(2026, 6, 15);

    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 6, 15, 10, 0, 0, TimeSpan.Zero));

    private TaskItem CreateValid(DateOnly? dueDate = null) =>
        TaskItem.Create(UserId, "Buy milk", "Two litres", TaskItemStatus.InProgress, dueDate, _time);

    [Fact]
    public void Create_ValidData_SetsAllFields()
    {
        var task = TaskItem.Create(UserId, "Buy milk", "Two litres", TaskItemStatus.InProgress, Today.AddDays(3), _time);

        Assert.Equal("Buy milk", task.Title);
        Assert.Equal("Two litres", task.Description);
        Assert.Equal(TaskItemStatus.InProgress, task.Status);
        Assert.Equal(Today.AddDays(3), task.DueDate);
        Assert.Equal(UserId, task.UserId);
    }

    [Fact]
    public void Create_StatusNotGiven_DefaultsToTodo()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, null, null, _time);

        Assert.Equal(TaskItemStatus.Todo, task.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyOrWhitespaceTitle_ThrowsWithTitleError(string title)
    {
        var ex = Assert.Throws<TaskValidationException>(
            () => TaskItem.Create(UserId, title, null, null, null, _time));

        Assert.Equal(["title"], ex.Errors.Keys);
        Assert.NotEmpty(ex.Errors["title"]);
    }

    [Fact]
    public void Create_TitleOver200Characters_ThrowsWithTitleError()
    {
        var ex = Assert.Throws<TaskValidationException>(
            () => TaskItem.Create(UserId, new string('a', 201), null, null, null, _time));

        Assert.Equal(["title"], ex.Errors.Keys);
    }

    [Fact]
    public void Create_TitleOf200Characters_Succeeds()
    {
        var task = TaskItem.Create(UserId, new string('a', 200), null, null, null, _time);

        Assert.Equal(200, task.Title.Length);
    }

    [Fact]
    public void Create_DescriptionOver1000Characters_ThrowsWithDescriptionError()
    {
        var ex = Assert.Throws<TaskValidationException>(
            () => TaskItem.Create(UserId, "Buy milk", new string('a', 1001), null, null, _time));

        Assert.Equal(["description"], ex.Errors.Keys);
    }

    [Fact]
    public void Create_NoDescription_Succeeds()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, null, null, _time);

        Assert.Null(task.Description);
    }

    [Fact]
    public void Create_UndefinedStatus_ThrowsWithStatusError()
    {
        var ex = Assert.Throws<TaskValidationException>(
            () => TaskItem.Create(UserId, "Buy milk", null, (TaskItemStatus)99, null, _time));

        Assert.Equal(["status"], ex.Errors.Keys);
    }

    [Fact]
    public void Create_DueDateBeforeToday_ThrowsWithDueDateError()
    {
        var ex = Assert.Throws<TaskValidationException>(
            () => TaskItem.Create(UserId, "Buy milk", null, null, Today.AddDays(-1), _time));

        Assert.Equal(["dueDate"], ex.Errors.Keys);
    }

    [Fact]
    public void Create_DueDateToday_Succeeds()
    {
        var task = TaskItem.Create(UserId, "Buy milk", null, null, Today, _time);

        Assert.Equal(Today, task.DueDate);
    }

    [Fact]
    public void Create_SeveralViolations_ReportsEachField()
    {
        var ex = Assert.Throws<TaskValidationException>(
            () => TaskItem.Create(UserId, "", new string('a', 1001), (TaskItemStatus)99, Today.AddDays(-1), _time));

        Assert.Equal(["description", "dueDate", "status", "title"], ex.Errors.Keys.Order());
    }

    [Fact]
    public void Update_UnchangedPastDueDate_Succeeds()
    {
        var task = CreateValid(dueDate: Today);
        _time.Advance(TimeSpan.FromDays(5));

        task.Update("Buy oat milk", null, TaskItemStatus.Done, Today, _time);

        Assert.Equal("Buy oat milk", task.Title);
        Assert.Equal(TaskItemStatus.Done, task.Status);
        Assert.Equal(Today, task.DueDate);
    }

    [Fact]
    public void Update_ChangedToPastDueDate_ThrowsWithDueDateError()
    {
        var task = CreateValid(dueDate: Today.AddDays(3));

        var ex = Assert.Throws<TaskValidationException>(
            () => task.Update("Buy milk", null, null, Today.AddDays(-1), _time));

        Assert.Equal(["dueDate"], ex.Errors.Keys);
    }

    [Fact]
    public void Create_ValidData_IsNotDeleted()
    {
        var task = CreateValid();

        Assert.Null(task.DeletedAt);
    }

    [Fact]
    public void Delete_ExistingTask_SetsDeletedAtToNow()
    {
        var task = CreateValid();
        _time.Advance(TimeSpan.FromHours(2));

        task.Delete(_time);

        Assert.Equal(_time.GetUtcNow(), task.DeletedAt);
    }

    [Fact]
    public void Update_InvalidData_LeavesTaskUnchanged()
    {
        var task = CreateValid(dueDate: Today.AddDays(3));

        Assert.Throws<TaskValidationException>(
            () => task.Update("", "Other", TaskItemStatus.Done, Today.AddDays(5), _time));

        Assert.Equal("Buy milk", task.Title);
        Assert.Equal("Two litres", task.Description);
        Assert.Equal(TaskItemStatus.InProgress, task.Status);
        Assert.Equal(Today.AddDays(3), task.DueDate);
    }
}
