using FluentValidation;
using LeaveManagement.Application.LeaveRequests.Dtos;

namespace LeaveManagement.Application.LeaveRequests.Validators;

public sealed class UpdateLeaveRequestRequestValidator : AbstractValidator<UpdateLeaveRequestRequest>
{
    public UpdateLeaveRequestRequestValidator()
    {
    }
}