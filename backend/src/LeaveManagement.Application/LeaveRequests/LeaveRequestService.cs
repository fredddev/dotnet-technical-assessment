using FluentValidation;
using LeaveManagement.Application.Common.Exceptions;
using LeaveManagement.Application.Common.Interfaces;
using LeaveManagement.Application.LeaveRequests.Dtos;
using LeaveManagement.Application.LeaveRequests.Mappings;
using LeaveManagement.Domain.Entities;
using LeaveManagement.Domain.Enums;
using LeaveManagement.Domain.Exceptions;
using LeaveManagement.Domain.Policies;
using LeaveManagement.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace LeaveManagement.Application.LeaveRequests;

public sealed class LeaveRequestService : ILeaveRequestService
{
    private readonly ILeaveRequestRepository _repository;
    private readonly IValidator<CreateLeaveRequestRequest> _createValidator;
    private readonly IValidator<UpdateLeaveRequestRequest> _updateValidator;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<LeaveRequestService> _logger;

    public LeaveRequestService(
        ILeaveRequestRepository repository,
        IValidator<CreateLeaveRequestRequest> createValidator,
        IValidator<UpdateLeaveRequestRequest> updateValidator,
        TimeProvider timeProvider,
        ILogger<LeaveRequestService> logger)
    {
        _repository = repository;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<LeaveRequestDto> CreateAsync(Guid userId, CreateLeaveRequestRequest request, CancellationToken ct)
    {
        await _createValidator.ValidateAndThrowAsync(request, ct);

        var period = new DateRange(request.StartDate, request.EndDate);
        var leaveRequest = LeaveRequest.Create(userId, request.Type, period, request.Reason, Today());

        await EnsureNoOverlapAndEnoughBalanceAsync(userId, excludedId: null, request.Type, period, ct);

        await _repository.AddAsync(leaveRequest, ct);

        _logger.LogInformation("Leave request {LeaveRequestId} created by user {UserId}", leaveRequest.Id, userId);

        return leaveRequest.ToDto();
    }

    public async Task<LeaveRequestDto> GetByIdAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var leaveRequest = await GetOwnedAsync(userId, id, ct);

        return leaveRequest.ToDto();
    }

    public async Task<IReadOnlyList<LeaveRequestDto>> ListAsync(Guid userId, LeaveStatus? status, CancellationToken ct)
    {
        var leaveRequests = await _repository.ListByUserAsync(userId, status, ct);

        return [.. leaveRequests.Select(r => r.ToDto())];
    }

    public async Task<LeaveBalanceDto> GetBalanceAsync(Guid userId, CancellationToken ct)
    {
        var year = Today().Year;
        var active = await _repository.ListActiveByUserAsync(userId, ct);
        var used = VacationPolicy.UsedDays(active, year);

        return new LeaveBalanceDto(year, VacationPolicy.AnnualBusinessDays, used, VacationPolicy.AnnualBusinessDays - used);
    }

    public async Task UpdateAsync(Guid userId, Guid id, UpdateLeaveRequestRequest request, CancellationToken ct)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);

        var leaveRequest = await GetOwnedAsync(userId, id, ct);
        var period = new DateRange(request.StartDate, request.EndDate);

        leaveRequest.Update(request.Type, period, request.Reason, Today());

        await EnsureNoOverlapAndEnoughBalanceAsync(userId, excludedId: id, request.Type, period, ct);

        await _repository.UpdateAsync(leaveRequest, ct);
    }

    public async Task CancelAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var leaveRequest = await GetOwnedAsync(userId, id, ct);

        leaveRequest.Cancel();

        await _repository.UpdateAsync(leaveRequest, ct);

        _logger.LogInformation("Leave request {LeaveRequestId} cancelled by user {UserId}", id, userId);
    }

    private DateOnly Today() => DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

    private async Task<LeaveRequest> GetOwnedAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var leaveRequest = await _repository.GetByIdAsync(id, ct);

        if (leaveRequest is null || leaveRequest.UserId != userId)
        {
            throw new NotFoundException($"Leave request {id} was not found.");
        }

        return leaveRequest;
    }

    private async Task EnsureNoOverlapAndEnoughBalanceAsync(
        Guid userId, Guid? excludedId, LeaveType type, DateRange period, CancellationToken ct)
    {
        var active = await _repository.ListActiveByUserAsync(userId, ct);
        var others = active.Where(r => r.Id != excludedId).ToList();

        if (others.Any(r => r.Period.Overlaps(period)))
        {
            throw new BusinessRuleException("The leave request overlaps another active request.");
        }

        if (type is LeaveType.Vacation)
        {
            var used = VacationPolicy.UsedDays(others, period.Start.Year);

            if (used + period.BusinessDays() > VacationPolicy.AnnualBusinessDays)
            {
                throw new BusinessRuleException("The vacation request exceeds the available balance.");
            }
        }
    }
}
