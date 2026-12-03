using FluentValidation;
using LeaveManagement.Application.Auth;
using LeaveManagement.Application.Auth.Dtos;
using LeaveManagement.Application.Auth.Validators;
using LeaveManagement.Application.Common.Exceptions;
using LeaveManagement.Application.Common.Interfaces;
using LeaveManagement.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;

namespace LeaveManagement.Application.UnitTests.Auth;

public class AuthServiceTests
{
    private const string FullName = "Ana Perez";
    private const string Email = "ana@example.com";
    private const string Password = "Passw0rd!";
    private const string PasswordHash = "hashed-password";
    private const string Token = "jwt-token";

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly IJwtTokenGenerator _tokens = Substitute.For<IJwtTokenGenerator>();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        // The hasher behaves like a real one, but only for Password.
        _hasher.Hash(Password).Returns(PasswordHash);
        _hasher.Verify(PasswordHash, Password).Returns(true);

        _sut = new AuthService(
            _users,
            _hasher,
            _tokens,
            new RegisterRequestValidator(),
            new LoginRequestValidator(),
            NullLogger<AuthService>.Instance);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---------- Register ----------

    [Fact]
    public async Task Register_WithInvalidRequest_ShouldThrowValidationException()
    {
        // Arrange
        var request = ValidRegisterRequest() with { Email = "not-an-email" };

        // Act
        var act = () => _sut.RegisterAsync(request, Ct);

        // Assert
        await act.ShouldThrowAsync<ValidationException>();
        await _users.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_WithValidRequest_ShouldStoreHashedPasswordAndReturnUser()
    {
        // Act
        var result = await _sut.RegisterAsync(ValidRegisterRequest(), Ct);

        // Assert
        result.FullName.ShouldBe(FullName);
        result.Email.ShouldBe(Email);
        await _users.Received(1).AddAsync(
            Arg.Is<User>(u => u.Id == result.Id && u.PasswordHash == PasswordHash),
            Ct);
    }

    [Fact]
    public async Task Register_WhenEmailExists_ShouldThrowConflictException()
    {
        // Arrange
        _users.ExistsByEmailAsync(Email, Arg.Any<CancellationToken>()).Returns(true);

        // Act
        var act = () => _sut.RegisterAsync(ValidRegisterRequest(), Ct);

        // Assert
        await act.ShouldThrowAsync<ConflictException>();
        await _users.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_WhenEmailExistsWithDifferentCase_ShouldThrowConflictException()
    {
        // Arrange
        _users.ExistsByEmailAsync(Email, Arg.Any<CancellationToken>()).Returns(true);
        var request = ValidRegisterRequest() with { Email = "Ana@Example.COM" };

        // Act
        var act = () => _sut.RegisterAsync(request, Ct);

        // Assert
        await act.ShouldThrowAsync<ConflictException>();
    }

    // ---------- Login ----------

    [Fact]
    public async Task Login_WithInvalidRequest_ShouldThrowValidationException()
    {
        // Arrange
        var request = new LoginRequest(string.Empty, string.Empty);

        // Act
        var act = () => _sut.LoginAsync(request, Ct);

        // Assert
        await act.ShouldThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnToken()
    {
        // Arrange
        StubExistingUser();

        // Act
        var result = await _sut.LoginAsync(new LoginRequest(Email, Password), Ct);

        // Assert
        result.ShouldBe(new AuthResponse(Token));
    }

    [Fact]
    public async Task Login_WithUnknownEmail_ShouldThrowInvalidCredentialsException()
    {
        // Arrange
        var request = new LoginRequest("nobody@example.com", Password);

        // Act
        var act = () => _sut.LoginAsync(request, Ct);

        // Assert
        await act.ShouldThrowAsync<InvalidCredentialsException>();
        _tokens.DidNotReceive().Generate(Arg.Any<User>());
    }

    [Fact]
    public async Task Login_WithWrongPassword_ShouldThrowInvalidCredentialsException()
    {
        // Arrange
        StubExistingUser();
        var request = new LoginRequest(Email, "WrongPass1");

        // Act
        var act = () => _sut.LoginAsync(request, Ct);

        // Assert
        await act.ShouldThrowAsync<InvalidCredentialsException>();
        _tokens.DidNotReceive().Generate(Arg.Any<User>());
    }

    [Fact]
    public async Task Login_WithDifferentCaseEmail_ShouldReturnToken()
    {
        // Arrange
        StubExistingUser();
        var request = new LoginRequest("  Ana@Example.COM ", Password);

        // Act
        var result = await _sut.LoginAsync(request, Ct);

        // Assert
        result.ShouldBe(new AuthResponse(Token));
    }

    // ---------- GetUser ----------

    [Fact]
    public async Task GetUser_ShouldReturnUserDto()
    {
        // Arrange
        var user = User.Create(Email, FullName, PasswordHash);
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        // Act
        var result = await _sut.GetUserAsync(user.Id, Ct);

        // Assert
        result.ShouldBe(new UserDto(user.Id, FullName, Email));
    }

    [Fact]
    public async Task GetUser_WhenUserDoesNotExist_ShouldThrowNotFoundException()
    {
        // Act
        var act = () => _sut.GetUserAsync(Guid.NewGuid(), Ct);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
    }

    // ---------- Helpers ----------

    private static RegisterRequest ValidRegisterRequest() => new(FullName, Email, Password);

    private User StubExistingUser()
    {
        var user = User.Create(Email, FullName, PasswordHash);
        _users.GetByEmailAsync(Email, Arg.Any<CancellationToken>()).Returns(user);
        _tokens.Generate(user).Returns(Token);
        return user;
    }
}
