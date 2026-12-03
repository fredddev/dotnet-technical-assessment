using FluentValidation;
using LeaveManagement.Application.Common.Exceptions;
using LeaveManagement.Application.Common.Interfaces;
using LeaveManagement.Application.LeaveRequests;
using LeaveManagement.Application.LeaveRequests.Dtos;
using LeaveManagement.Application.LeaveRequests.Validators;
using LeaveManagement.Domain.Entities;
using LeaveManagement.Domain.Enums;
using LeaveManagement.Domain.Exceptions;
using LeaveManagement.Domain.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;

namespace LeaveManagement.Application.UnitTests.LeaveRequests;

public class LeaveRequestServiceTests
{
    // Tuesday, December 1, 2026. Every "today" in these tests comes from here.
    private static readonly DateOnly Today = new(2026, 12, 1);

    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private readonly ILeaveRequestRepository _repository = Substitute.For<ILeaveRequestRepository>();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly LeaveRequestService _sut;

    public LeaveRequestServiceTests()
    {
        _repository.ListActiveByUserAsync(UserId, Arg.Any<CancellationToken>()).Returns(Array.Empty<LeaveRequest>());

        _sut = new LeaveRequestService(
            _repository,
            new CreateLeaveRequestRequestValidator(),
            new UpdateLeaveRequestRequestValidator(),
            _time,
            NullLogger<LeaveRequestService>.Instance);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---------- Create ----------

    [Fact]
    public async Task Create_WithInvalidRequest_ShouldThrowValidationException()
    {
        // Arrange
        var request = new CreateLeaveRequestRequest(LeaveType.Vacation, default, Dec(11), null);

        // Act
        var act = () => _sut.CreateAsync(UserId, request, Ct);

        // Assert
        await act.ShouldThrowAsync<ValidationException>();
        await _repository.DidNotReceive().AddAsync(Arg.Any<LeaveRequest>(), Arg.Any<CancellationToken>());
    }

    // ---------- Helpers ----------

    private static DateOnly Dec(int day) => new(2026, 12, day);
}
