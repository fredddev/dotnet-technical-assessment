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

    [Theory]
    [InlineData(Password, true)]
    [InlineData("WrongPass1", false)]
    public void Verify_ShouldAcceptTheRightPasswordAndRejectAWrongOne(string password, bool expected)
    {
        // Arrange
        var hash = _sut.Hash(Password);

        // Act
        var result = _sut.Verify(hash, password);

        // Assert
        result.ShouldBe(expected);
    }
}
