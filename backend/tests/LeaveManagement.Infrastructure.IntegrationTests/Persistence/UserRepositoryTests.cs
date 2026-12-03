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

    [Fact]
    public async Task GetByEmailAsync_WhenUserExists_ShouldReturnUser()
    {
        // Arrange
        var user = await AddUserAsync(Email);
        await using var context = CreateContext();

        // Act
        var result = await new UserRepository(context).GetByEmailAsync(Email, Ct);

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(user.Id);
    }

    [Theory]
    [InlineData(Email, true)]
    [InlineData("other@example.com", false)]
    public async Task ExistsByEmailAsync_ShouldTellWhetherTheEmailIsRegistered(string email, bool expected)
    {
        // Arrange
        await AddUserAsync(Email);
        await using var context = CreateContext();

        // Act
        var result = await new UserRepository(context).ExistsByEmailAsync(email, Ct);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public async Task AddAsync_WhenEmailAlreadyExists_ShouldThrowDbUpdateException()
    {
        // Arrange
        await AddUserAsync(Email);
        var duplicate = User.Create(Email, "Another Ana", "another-hash");
        await using var context = CreateContext();

        // Act
        var act = () => new UserRepository(context).AddAsync(duplicate, Ct);

        // Assert
        await act.ShouldThrowAsync<DbUpdateException>();
    }

    // ---------- Helpers ----------

    private async Task<User> AddUserAsync(string email)
    {
        var user = User.Create(email, "Ana Perez", "hashed-password");
        await using var context = CreateContext();
        await new UserRepository(context).AddAsync(user, Ct);
        return user;
    }
}
