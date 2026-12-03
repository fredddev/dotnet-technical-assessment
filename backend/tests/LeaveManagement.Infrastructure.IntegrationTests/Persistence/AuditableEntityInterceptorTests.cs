using LeaveManagement.Domain.Entities;
using Shouldly;

namespace LeaveManagement.Infrastructure.IntegrationTests.Persistence;

public class AuditableEntityInterceptorTests : SqliteTestBase
{
    [Fact]
    public async Task SaveChanges_WhenEntityIsAdded_ShouldSetCreatedAtAndUpdatedAt()
    {
        // Arrange
        var user = User.Create("ana@example.com", "Ana Perez", "hashed-password");
        await using var context = CreateContext();
        context.Users.Add(user);

        // Act
        await context.SaveChangesAsync(Ct);

        // Assert
        user.CreatedAt.ShouldBe(Time.GetUtcNow());
        user.UpdatedAt.ShouldBe(Time.GetUtcNow());
    }

    [Fact]
    public async Task SaveChanges_WhenEntityIsModified_ShouldUpdateOnlyUpdatedAt()
    {
        // Arrange
        var user = User.Create("ana@example.com", "Ana Perez", "hashed-password");
        await using (var context = CreateContext())
        {
            context.Users.Add(user);
            await context.SaveChangesAsync(Ct);
        }

        var createdAt = Time.GetUtcNow();
        Time.Advance(TimeSpan.FromHours(1));

        await using var updateContext = CreateContext();
        updateContext.Users.Update(user);

        // Act
        await updateContext.SaveChangesAsync(Ct);

        // Assert
        user.CreatedAt.ShouldBe(createdAt);
        user.UpdatedAt.ShouldBe(Time.GetUtcNow());
    }
}
