using LeaveManagement.Domain.Entities;

namespace LeaveManagement.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    string Generate(User user);
}