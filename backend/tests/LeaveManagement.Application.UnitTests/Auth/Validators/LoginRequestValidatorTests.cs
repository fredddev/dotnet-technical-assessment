using FluentValidation.TestHelper;
using LeaveManagement.Application.Auth.Dtos;
using LeaveManagement.Application.Auth.Validators;

namespace LeaveManagement.Application.UnitTests.Auth.Validators;

public class LoginRequestValidatorTests
{
    private readonly LoginRequestValidator _validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_WhenEmailIsMissing_ShouldHaveError(string? email)
    {
        // Arrange
        var request = ValidRequest() with { Email = email! };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_WhenPasswordIsMissing_ShouldHaveError(string? password)
    {
        // Arrange
        var request = ValidRequest() with { Password = password! };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    private static LoginRequest ValidRequest() => new("ana@example.com", "Secret123!");
}
