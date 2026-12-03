namespace TaskManagement.Api.Tests;

public class SmokeTests
{
    [Fact]
    public void ApiAssembly_WhenReferenced_HasExpectedName()
    {
        var name = typeof(Program).Assembly.GetName().Name;

        Assert.Equal("TaskManagement.Api", name);
    }
}
