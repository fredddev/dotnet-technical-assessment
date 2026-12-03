using LeaveManagement.Application.Auth.Dtos;
using LeaveManagement.Domain.Entities;

namespace LeaveManagement.Application.Auth.Mappings;

public static class UserMappings
{
    public static UserDto ToDto(this User user) => new(user.Id, user.FullName, user.Email);
}
