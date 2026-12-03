using FluentValidation;
using LeaveManagement.Application.Common.Exceptions;
using LeaveManagement.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace LeaveManagement.Api.Common.Errors;

public sealed class ProblemDetailsExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<ProblemDetailsExceptionHandler> _logger;

    public ProblemDetailsExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<ProblemDetailsExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails problemDetails = exception switch
        {
            ValidationException validation => new ValidationProblemDetails(ToErrors(validation))
            {
                Status = StatusCodes.Status400BadRequest,
            },
            InvalidCredentialsException => Problem(StatusCodes.Status401Unauthorized, exception.Message),
            NotFoundException => Problem(StatusCodes.Status404NotFound, exception.Message),
            ConflictException => Problem(StatusCodes.Status409Conflict, exception.Message),
            BusinessRuleException => Problem(StatusCodes.Status422UnprocessableEntity, exception.Message),
            // Never expose internal details (SQL, connection strings, stack traces) to the client.
            _ => Problem(StatusCodes.Status500InternalServerError, "An unexpected error occurred."),
        };

        // Expected exceptions (400, 401, 404, 409, 422) are not system errors: only 500s are logged as errors.
        if (problemDetails.Status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = problemDetails.Status!.Value;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
        });
    }

    private static ProblemDetails Problem(int status, string detail) =>
        new() { Status = status, Detail = detail };

    private static Dictionary<string, string[]> ToErrors(ValidationException exception) =>
        exception.Errors
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());
}
