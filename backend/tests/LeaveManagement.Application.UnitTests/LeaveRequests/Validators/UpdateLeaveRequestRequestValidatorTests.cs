using FluentValidation.TestHelper;
using LeaveManagement.Application.LeaveRequests.Dtos;
using LeaveManagement.Application.LeaveRequests.Validators;
using LeaveManagement.Domain.Enums;

namespace LeaveManagement.Application.UnitTests.LeaveRequests.Validators;

public class UpdateLeaveRequestRequestValidatorTests
{
    private readonly UpdateLeaveRequestRequestValidator _validator = new();

    [Fact]
    public void Validate_WhenTypeIsNotDefined_ShouldHaveError()
    {
        var result = _validator.TestValidate(ValidRequest() with { Type = (LeaveType)99 });

        result.ShouldHaveValidationErrorFor(x => x.Type);
    }

    [Fact]
    public void Validate_WhenStartDateIsMissing_ShouldHaveError()
    {
        var result = _validator.TestValidate(ValidRequest() with { StartDate = default });

        result.ShouldHaveValidationErrorFor(x => x.StartDate);
    }

    [Fact]
    public void Validate_WhenEndDateIsMissing_ShouldHaveError()
    {
        var result = _validator.TestValidate(ValidRequest() with { EndDate = default });

        result.ShouldHaveValidationErrorFor(x => x.EndDate);
    }

    [Fact]
    public void Validate_WhenReasonIsLongerThan500Characters_ShouldHaveError()
    {
        var result = _validator.TestValidate(ValidRequest() with { Reason = new string('a', 501) });

        result.ShouldHaveValidationErrorFor(x => x.Reason);
    }

    [Fact]
    public void Validate_WithValidRequestWithoutReason_ShouldNotHaveErrors()
    {
        var result = _validator.TestValidate(ValidRequest() with { Reason = null });

        result.ShouldNotHaveAnyValidationErrors();
    }

    private static UpdateLeaveRequestRequest ValidRequest() =>
        new(LeaveType.Vacation, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 11), "Family trip");
}
