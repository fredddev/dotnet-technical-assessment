using LeaveManagement.Api.Common.Errors;
using LeaveManagement.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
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
}
