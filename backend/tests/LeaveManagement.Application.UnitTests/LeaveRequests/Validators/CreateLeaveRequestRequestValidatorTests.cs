using FluentValidation.TestHelper;
using LeaveManagement.Application.LeaveRequests.Dtos;
using LeaveManagement.Application.LeaveRequests.Validators;
using LeaveManagement.Domain.Enums;

namespace LeaveManagement.Application.UnitTests.LeaveRequests.Validators;

public class CreateLeaveRequestRequestValidatorTests
{
    private readonly CreateLeaveRequestRequestValidator _validator = new();

    [Fact]
    public void Validate_WhenTypeIsNotDefined_ShouldHaveError()
    {
        // Arrange
        var request = ValidRequest() with { Type = (LeaveType)99 };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Type);
    }

    [Fact]
    public void Validate_WhenStartDateIsMissing_ShouldHaveError()
    {
        // Arrange
        var request = ValidRequest() with { StartDate = default };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.StartDate);
    }

    [Fact]
    public void Validate_WhenEndDateIsMissing_ShouldHaveError()
    {
        // Arrange
        var request = ValidRequest() with { EndDate = default };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EndDate);
    }

    [Fact]
    public void Validate_WhenReasonIsLongerThan500Characters_ShouldHaveError()
    {
        // Arrange
        var request = ValidRequest() with { Reason = new string('a', 501) };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Reason);
    }

    private static CreateLeaveRequestRequest ValidRequest() =>
        new(LeaveType.Vacation, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 11), "Family trip");
}
