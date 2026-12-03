using LeaveManagement.Infrastructure.Identity;
using Shouldly;

namespace LeaveManagement.Infrastructure.IntegrationTests.Identity;

public class PasswordHasherTests
{
    private const string Password = "Demo123!";

    private readonly PasswordHasher _sut = new();

    [Fact]
    public void Hash_ShouldNotReturnThePlainPassword()
    {
        // Act
        var hash = _sut.Hash(Password);

        // Assert
        hash.ShouldNotBeNullOrWhiteSpace();
        hash.ShouldNotContain(Password);
    }
}
