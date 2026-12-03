using LeaveManagement.Application.Auth.Dtos;

namespace LeaveManagement.Application.Auth;

public interface IAuthService
{
    Task<UserDto> RegisterAsync(RegisterRequest request, CancellationToken ct);

    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);

    Task<UserDto> GetUserAsync(Guid userId, CancellationToken ct);
}
