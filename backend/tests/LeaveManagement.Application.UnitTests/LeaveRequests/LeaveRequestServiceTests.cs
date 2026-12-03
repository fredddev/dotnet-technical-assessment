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

    [Fact]
    public async Task Create_WithValidRequest_ShouldAddAndReturnPendingDto()
    {
        // Arrange
        var request = new CreateLeaveRequestRequest(LeaveType.Vacation, Dec(7), Dec(11), "Family trip");

        // Act
        var result = await _sut.CreateAsync(UserId, request, Ct);

        // Assert
        result.Status.ShouldBe(LeaveStatus.Pending);
        result.Type.ShouldBe(LeaveType.Vacation);
        result.StartDate.ShouldBe(Dec(7));
        result.EndDate.ShouldBe(Dec(11));
        result.Reason.ShouldBe("Family trip");
        await _repository.Received(1).AddAsync(Arg.Is<LeaveRequest>(r => r.Id == result.Id && r.UserId == UserId), Ct);
    }

    [Fact]
    public async Task Create_WhenOverlapsActiveRequest_ShouldThrowBusinessRuleException()
    {
        // Arrange
        StubActiveRequests(Pending(LeaveType.Personal, Dec(10), Dec(14)));
        var request = new CreateLeaveRequestRequest(LeaveType.Vacation, Dec(7), Dec(11), null);

        // Act
        var act = () => _sut.CreateAsync(UserId, request, Ct);

        // Assert
        await act.ShouldThrowAsync<BusinessRuleException>();
        await _repository.DidNotReceive().AddAsync(Arg.Any<LeaveRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WhenVacationExceedsBalance_ShouldThrowBusinessRuleException()
    {
        // Arrange
        StubActiveRequests(ThirteenDaysOfVacation());
        var request = new CreateLeaveRequestRequest(LeaveType.Vacation, Dec(28), Dec(30), null); // 3 business days

        // Act
        var act = () => _sut.CreateAsync(UserId, request, Ct);

        // Assert
        await act.ShouldThrowAsync<BusinessRuleException>();
        await _repository.DidNotReceive().AddAsync(Arg.Any<LeaveRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WhenVacationUsesExactlyRemainingBalance_ShouldSucceed()
    {
        // Arrange
        StubActiveRequests(ThirteenDaysOfVacation());
        var request = new CreateLeaveRequestRequest(LeaveType.Vacation, Dec(28), Dec(29), null); // 2 business days

        // Act
        await _sut.CreateAsync(UserId, request, Ct);

        // Assert
        await _repository.Received(1).AddAsync(Arg.Any<LeaveRequest>(), Ct);
    }

    [Fact]
    public async Task Create_WhenSickLeaveExceedsVacationBalance_ShouldSucceed()
    {
        // Arrange
        StubActiveRequests(ThirteenDaysOfVacation());
        var request = new CreateLeaveRequestRequest(LeaveType.Sick, Dec(28), Dec(31), null); // 4 business days

        // Act
        await _sut.CreateAsync(UserId, request, Ct);

        // Assert
        await _repository.Received(1).AddAsync(Arg.Any<LeaveRequest>(), Ct);
    }

    // ---------- GetById ----------

    [Fact]
    public async Task GetById_WhenRequestBelongsToUser_ShouldReturnDto()
    {
        // Arrange
        var existing = StubExisting(Pending(LeaveType.Vacation, Dec(7), Dec(11)));

        // Act
        var result = await _sut.GetByIdAsync(UserId, existing.Id, Ct);

        // Assert
        result.Id.ShouldBe(existing.Id);
        result.StartDate.ShouldBe(Dec(7));
    }

    [Fact]
    public async Task GetById_WhenRequestDoesNotExist_ShouldThrowNotFoundException()
    {
        // Act
        var act = () => _sut.GetByIdAsync(UserId, Guid.NewGuid(), Ct);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetById_WhenRequestBelongsToAnotherUser_ShouldThrowNotFoundException()
    {
        // Arrange
        var someoneElses = StubExisting(Pending(LeaveType.Vacation, Dec(7), Dec(11), OtherUserId));

        // Act
        var act = () => _sut.GetByIdAsync(UserId, someoneElses.Id, Ct);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
    }

    // ---------- Update ----------

    [Fact]
    public async Task Update_WithValidRequest_ShouldUpdateAndPersist()
    {
        // Arrange
        var existing = StubExisting(Pending(LeaveType.Vacation, Dec(7), Dec(11)));
        var request = new UpdateLeaveRequestRequest(LeaveType.Personal, Dec(14), Dec(15), "Moving house");

        // Act
        await _sut.UpdateAsync(UserId, existing.Id, request, Ct);

        // Assert
        existing.Type.ShouldBe(LeaveType.Personal);
        existing.Period.ShouldBe(new DateRange(Dec(14), Dec(15)));
        existing.Reason.ShouldBe("Moving house");
        await _repository.Received(1).UpdateAsync(existing, Ct);
    }

    [Fact]
    public async Task Update_WithInvalidRequest_ShouldThrowValidationException()
    {
        // Arrange
        var existing = StubExisting(Pending(LeaveType.Vacation, Dec(7), Dec(11)));
        var request = new UpdateLeaveRequestRequest(LeaveType.Vacation, Dec(7), default, null);

        // Act
        var act = () => _sut.UpdateAsync(UserId, existing.Id, request, Ct);

        // Assert
        await act.ShouldThrowAsync<ValidationException>();
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<LeaveRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_WhenRequestBelongsToAnotherUser_ShouldThrowNotFoundException()
    {
        // Arrange
        var someoneElses = StubExisting(Pending(LeaveType.Vacation, Dec(7), Dec(11), OtherUserId));
        var request = new UpdateLeaveRequestRequest(LeaveType.Vacation, Dec(14), Dec(15), null);

        // Act
        var act = () => _sut.UpdateAsync(UserId, someoneElses.Id, request, Ct);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<LeaveRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_WhenOverlapsAnotherActiveRequest_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var existing = StubExisting(Pending(LeaveType.Vacation, Dec(7), Dec(11)));
        StubActiveRequests(existing, Pending(LeaveType.Personal, Dec(14), Dec(15)));
        var request = new UpdateLeaveRequestRequest(LeaveType.Vacation, Dec(10), Dec(14), null);

        // Act
        var act = () => _sut.UpdateAsync(UserId, existing.Id, request, Ct);

        // Assert
        await act.ShouldThrowAsync<BusinessRuleException>();
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<LeaveRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_WhenExtendingTheSameRequest_ShouldExcludeItFromOverlapAndBalance()
    {
        // Arrange
        var vacations = ThirteenDaysOfVacation();
        var existing = StubExisting(vacations[2]); // December 21-23, 3 of the 13 days
        StubActiveRequests(vacations);
        var request = new UpdateLeaveRequestRequest(LeaveType.Vacation, Dec(21), Dec(24), null); // 4 business days

        // Act
        await _sut.UpdateAsync(UserId, existing.Id, request, Ct);

        // Assert
        await _repository.Received(1).UpdateAsync(existing, Ct);
    }

    [Fact]
    public async Task Update_WhenVacationExceedsBalance_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var existing = StubExisting(Pending(LeaveType.Vacation, Dec(28), Dec(29)));
        StubActiveRequests([.. ThirteenDaysOfVacation(), existing]);
        var request = new UpdateLeaveRequestRequest(LeaveType.Vacation, Dec(28), Dec(30), null); // 3 business days

        // Act
        var act = () => _sut.UpdateAsync(UserId, existing.Id, request, Ct);

        // Assert
        await act.ShouldThrowAsync<BusinessRuleException>();
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<LeaveRequest>(), Arg.Any<CancellationToken>());
    }

    // ---------- Cancel ----------

    [Fact]
    public async Task Cancel_WhenPending_ShouldCancelAndPersist()
    {
        // Arrange
        var existing = StubExisting(Pending(LeaveType.Vacation, Dec(7), Dec(11)));

        // Act
        await _sut.CancelAsync(UserId, existing.Id, Ct);

        // Assert
        existing.Status.ShouldBe(LeaveStatus.Cancelled);
        await _repository.Received(1).UpdateAsync(existing, Ct);
    }

    [Fact]
    public async Task Cancel_WhenRequestBelongsToAnotherUser_ShouldThrowNotFoundException()
    {
        // Arrange
        var someoneElses = StubExisting(Pending(LeaveType.Vacation, Dec(7), Dec(11), OtherUserId));

        // Act
        var act = () => _sut.CancelAsync(UserId, someoneElses.Id, Ct);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
        someoneElses.Status.ShouldBe(LeaveStatus.Pending);
    }

    // ---------- List and balance ----------

    [Fact]
    public async Task List_WithStatusFilter_ShouldPassFilterToRepositoryAndMapResults()
    {
        // Arrange
        var pending = Pending(LeaveType.Vacation, Dec(7), Dec(11));
        _repository.ListByUserAsync(UserId, LeaveStatus.Pending, Ct).Returns([pending]);

        // Act
        var result = await _sut.ListAsync(UserId, LeaveStatus.Pending, Ct);

        // Assert
        result.ShouldHaveSingleItem().Id.ShouldBe(pending.Id);
    }

    [Fact]
    public async Task GetBalance_ShouldReturnAllowedUsedAndRemaining()
    {
        // Arrange
        StubActiveRequests(Pending(LeaveType.Vacation, Dec(7), Dec(9))); // 3 business days

        // Act
        var result = await _sut.GetBalanceAsync(UserId, Ct);

        // Assert
        result.ShouldBe(new LeaveBalanceDto(Year: 2026, Allowed: 15, Used: 3, Remaining: 12));
    }

    private static DateOnly Dec(int day) => new(2026, 12, day);

    private static LeaveRequest Pending(LeaveType type, DateOnly start, DateOnly end, Guid? userId = null) =>
        LeaveRequest.Create(userId ?? UserId, type, new DateRange(start, end), null, Today);

    private void StubActiveRequests(params LeaveRequest[] requests) =>
        _repository.ListActiveByUserAsync(UserId, Arg.Any<CancellationToken>()).Returns(requests);

    // 5 + 5 + 3 = 13 business days, so only 2 remain.
    private static LeaveRequest[] ThirteenDaysOfVacation() =>
    [
        Pending(LeaveType.Vacation, Dec(7), Dec(11)),
        Pending(LeaveType.Vacation, Dec(14), Dec(18)),
        Pending(LeaveType.Vacation, Dec(21), Dec(23)),
    ];

    private LeaveRequest StubExisting(LeaveRequest leaveRequest)
    {
        _repository.GetByIdAsync(leaveRequest.Id, Arg.Any<CancellationToken>()).Returns(leaveRequest);
        return leaveRequest;
    }
}
