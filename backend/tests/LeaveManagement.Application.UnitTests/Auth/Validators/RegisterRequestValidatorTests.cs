using FluentValidation.TestHelper;
using LeaveManagement.Application.Auth.Dtos;
using LeaveManagement.Application.Auth.Validators;

namespace LeaveManagement.Application.UnitTests.Auth.Validators;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Validate_WhenEmailIsMissingOrInvalid_ShouldHaveError(string? email)
    {
        // Arrange
        var request = ValidRequest() with { Email = email! };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Validate_WhenEmailIsLongerThan256Characters_ShouldHaveError()
    {
        // Arrange
        var request = ValidRequest() with { Email = new string('a', 245) + "@example.com" }; // 257 characters

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")]
    public void Validate_WhenPasswordIsShorterThan8Characters_ShouldHaveError(string? password)
    {
        // Arrange
        var request = ValidRequest() with { Password = password! };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenFullNameIsMissing_ShouldHaveError(string? fullName)
    {
        // Arrange
        var request = ValidRequest() with { FullName = fullName! };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.FullName);
    }

    [Fact]
    public void Validate_WhenFullNameIsLongerThan200Characters_ShouldHaveError()
    {
        // Arrange
        var request = ValidRequest() with { FullName = new string('a', 201) };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.FullName);
    }

    [Fact]
    public void Validate_WithValidRequest_ShouldNotHaveErrors()
    {
        // Act
        var result = _validator.TestValidate(ValidRequest());

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    private static RegisterRequest ValidRequest() => new("Ana Torres", "ana@example.com", "Secret123!");
}
