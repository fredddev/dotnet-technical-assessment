using LeaveManagement.Domain.Entities;
using LeaveManagement.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace LeaveManagement.Infrastructure.IntegrationTests.Persistence;

public class UserRepositoryTests : SqliteTestBase
{
    private const string Email = "ana@example.com";

    [Fact]
    public async Task AddAsync_ThenGetByIdAsync_ShouldReturnTheSavedUser()
    {
        // Arrange
        var user = User.Create(Email, "Ana Perez", "hashed-password");

        // Act
        await using (var context = CreateContext())
        {
            await new UserRepository(context).AddAsync(user, Ct);
        }

        await using var readContext = CreateContext();
        var result = await new UserRepository(readContext).GetByIdAsync(user.Id, Ct);

        // Assert
        result.ShouldNotBeNull();
        result.Email.ShouldBe(Email);
        result.FullName.ShouldBe("Ana Perez");
        result.PasswordHash.ShouldBe("hashed-password");
    }
}
