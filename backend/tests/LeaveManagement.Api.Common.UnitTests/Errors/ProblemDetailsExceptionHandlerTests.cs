using FluentValidation;
using FluentValidation.Results;
using LeaveManagement.Api.Common.Errors;
using LeaveManagement.Application.Common.Exceptions;
using LeaveManagement.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;

namespace LeaveManagement.Api.Common.UnitTests.Errors;

public class ProblemDetailsExceptionHandlerTests
{
    private readonly IProblemDetailsService _problemDetailsService = Substitute.For<IProblemDetailsService>();
    private readonly DefaultHttpContext _httpContext = new();
    private readonly ProblemDetailsExceptionHandler _sut;
    private ProblemDetailsContext? _written;

    public ProblemDetailsExceptionHandlerTests()
    {
        // Capture what the handler asks the service to write.
        _problemDetailsService
            .TryWriteAsync(Arg.Do<ProblemDetailsContext>(context => _written = context))
            .Returns(true);

        _sut = new ProblemDetailsExceptionHandler(_problemDetailsService, NullLogger<ProblemDetailsExceptionHandler>.Instance);
    }

    [Fact]
    public async Task TryHandleAsync_WithBusinessRuleException_ShouldReturn422WithTheMessage()
    {
        // Act
        var handled = await _sut.TryHandleAsync(
            _httpContext, new BusinessRuleException("The request overlaps another one."), TestContext.Current.CancellationToken);

        // Assert
        handled.ShouldBeTrue();
        _httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status422UnprocessableEntity);
        _written.ShouldNotBeNull();
        _written.ProblemDetails.Status.ShouldBe(StatusCodes.Status422UnprocessableEntity);
        _written.ProblemDetails.Detail.ShouldBe("The request overlaps another one.");
    }

    [Fact]
    public async Task TryHandleAsync_WithNotFoundException_ShouldReturn404()
    {
        // Act
        await _sut.TryHandleAsync(_httpContext, new NotFoundException("Leave request not found."), TestContext.Current.CancellationToken);

        // Assert
        _httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        _written!.ProblemDetails.Status.ShouldBe(StatusCodes.Status404NotFound);
        _written.ProblemDetails.Detail.ShouldBe("Leave request not found.");
    }

    [Fact]
    public async Task TryHandleAsync_WithConflictException_ShouldReturn409()
    {
        // Act
        await _sut.TryHandleAsync(_httpContext, new ConflictException("Email is already registered."), TestContext.Current.CancellationToken);

        // Assert
        _httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        _written!.ProblemDetails.Status.ShouldBe(StatusCodes.Status409Conflict);
        _written.ProblemDetails.Detail.ShouldBe("Email is already registered.");
    }

    [Fact]
    public async Task TryHandleAsync_WithInvalidCredentialsException_ShouldReturn401()
    {
        // Act
        await _sut.TryHandleAsync(_httpContext, new InvalidCredentialsException(), TestContext.Current.CancellationToken);

        // Assert
        _httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status401Unauthorized);
        _written!.ProblemDetails.Status.ShouldBe(StatusCodes.Status401Unauthorized);
        _written.ProblemDetails.Detail.ShouldBe("Invalid email or password.");
    }

    [Fact]
    public async Task TryHandleAsync_WithValidationException_ShouldReturn400WithFieldErrors()
    {
        // Arrange
        var exception = new ValidationException(
        [
            new ValidationFailure("Email", "Email is required."),
            new ValidationFailure("Email", "Email is not valid."),
            new ValidationFailure("Password", "Password is required."),
        ]);

        // Act
        await _sut.TryHandleAsync(_httpContext, exception, TestContext.Current.CancellationToken);

        // Assert
        _httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        var problem = _written!.ProblemDetails.ShouldBeOfType<ValidationProblemDetails>();
        problem.Status.ShouldBe(StatusCodes.Status400BadRequest);
        problem.Errors["Email"].ShouldBe(new[] { "Email is required.", "Email is not valid." });
        problem.Errors["Password"].ShouldBe(new[] { "Password is required." });
    }

    [Fact]
    public async Task TryHandleAsync_WithUnexpectedException_ShouldReturn500WithoutInternalDetails()
    {
        // Arrange
        var exception = new InvalidOperationException("Npgsql: password authentication failed for user postgres");

        // Act
        var handled = await _sut.TryHandleAsync(_httpContext, exception, TestContext.Current.CancellationToken);

        // Assert
        handled.ShouldBeTrue();
        _httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        _written!.ProblemDetails.Status.ShouldBe(StatusCodes.Status500InternalServerError);
        _written.ProblemDetails.Detail.ShouldBe("An unexpected error occurred.");
    }
}
