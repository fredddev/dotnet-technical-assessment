using LeaveManagement.Domain.Entities;
using Shouldly;

namespace LeaveManagement.Domain.UnitTests.Entities;

public class UserTests
{
    [Fact]
    public void Create_WithValidData_ShouldStoreValues()
    {
        // Act
        var user = User.Create("ana@example.com", "Ana Torres", "hashed-password");

        // Assert
        user.Id.ShouldNotBe(Guid.Empty);
        user.Email.ShouldBe("ana@example.com");
        user.FullName.ShouldBe("Ana Torres");
        user.PasswordHash.ShouldBe("hashed-password");
    }

    [Fact]
    public void Create_ShouldNormalizeEmail()
    {
        // Act
        var user = User.Create("  Ana@Example.COM ", "Ana Torres", "hashed-password");

        // Assert
        user.Email.ShouldBe("ana@example.com");
    }
}