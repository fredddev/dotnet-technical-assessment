using FluentValidation;
using LeaveManagement.Application.LeaveRequests.Dtos;

namespace LeaveManagement.Application.LeaveRequests.Validators;

public sealed class CreateLeaveRequestRequestValidator : AbstractValidator<CreateLeaveRequestRequest>
{
    public CreateLeaveRequestRequestValidator()
    {        
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.StartDate).NotEmpty();
        RuleFor(x => x.EndDate).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}