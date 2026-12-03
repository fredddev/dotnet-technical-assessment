using FluentValidation;
using LeaveManagement.Application.Auth.Dtos;

namespace LeaveManagement.Application.Auth.Validators;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
    }
}