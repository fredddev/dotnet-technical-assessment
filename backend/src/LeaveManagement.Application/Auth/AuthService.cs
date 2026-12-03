using FluentValidation;
using LeaveManagement.Application.Auth.Dtos;
using LeaveManagement.Application.Auth.Mappings;
using LeaveManagement.Application.Common.Exceptions;
using LeaveManagement.Application.Common.Interfaces;
using LeaveManagement.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace LeaveManagement.Application.Auth;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _tokenGenerator;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator tokenGenerator,
        IValidator<RegisterRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenGenerator = tokenGenerator;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _logger = logger;
    }

    public async Task<UserDto> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        await _registerValidator.ValidateAndThrowAsync(request, ct);

        var email = NormalizeEmail(request.Email);

        if (await _userRepository.ExistsByEmailAsync(email, ct))
        {
            throw new ConflictException("The email is already registered.");
        }

        var user = User.Create(email, request.FullName, _passwordHasher.Hash(request.Password));

        await _userRepository.AddAsync(user, ct);

        _logger.LogInformation("User {UserId} registered", user.Id);

        return user.ToDto();
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        await _loginValidator.ValidateAndThrowAsync(request, ct);

        var email = NormalizeEmail(request.Email);
        var user = await _userRepository.GetByEmailAsync(email, ct);

        if (user is null || !_passwordHasher.Verify(user.PasswordHash, request.Password))
        {
            _logger.LogWarning("Failed login attempt for {Email}", email);
            throw new InvalidCredentialsException();
        }

        return new AuthResponse(_tokenGenerator.Generate(user));
    }

    public async Task<UserDto> GetUserAsync(Guid userId, CancellationToken ct)
    {
        var user = await _userRepository.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException($"User {userId} was not found.");

        return user.ToDto();
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
