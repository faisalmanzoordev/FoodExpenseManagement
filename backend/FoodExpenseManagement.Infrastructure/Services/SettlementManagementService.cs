#nullable enable

using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.DTOs.Settlements;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodExpenseManagement.Infrastructure.Services;

public sealed class SettlementManagementService : ISettlementManagementService
{
    private const byte OpenPeriodStatus = 1;
    private const decimal MaximumAmount = 9999999999999999.99m;

    private readonly ApplicationDbContext _dbContext;

    public SettlementManagementService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ManagementResult<SettlementResponse>> CreateAsync(
        CreateSettlementRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateFields(
            request.PeriodId,
            request.PayerMemberId,
            request.ReceiverMemberId,
            request.SettlementDate,
            request.Amount,
            request.Description,
            out var periodId,
            out var payerMemberId,
            out var receiverMemberId,
            out var settlementDate,
            out var amount,
            out var description);

        if (validationMessage is not null)
        {
            return Validation(validationMessage);
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var period = await _dbContext.AccountingPeriods
            .SingleOrDefaultAsync(entity => entity.Id == periodId, cancellationToken);

        if (period is null)
        {
            return NotFound("Accounting period was not found.");
        }

        if (period.Status != OpenPeriodStatus)
        {
            return Conflict("Settlements can only be recorded while the accounting period is Open.");
        }

        if (!IsDateWithinPeriod(settlementDate, period))
        {
            return Validation("SettlementDate must be on or after StartDate and earlier than the period's exclusive EndDate.");
        }

        var members = await _dbContext.Members
            .AsNoTracking()
            .Where(member => member.Id == payerMemberId || member.Id == receiverMemberId)
            .ToDictionaryAsync(member => member.Id, cancellationToken);

        if (!members.TryGetValue(payerMemberId, out var payerMember) ||
            !members.TryGetValue(receiverMemberId, out var receiverMember))
        {
            return NotFound("The payer or receiver member was not found.");
        }

        if (!await AreBothMembersInSnapshotAsync(
                periodId,
                payerMemberId,
                receiverMemberId,
                cancellationToken))
        {
            return Validation("Both payer and receiver must be included in this period's share snapshot.");
        }

        var settlement = new MemberTransferSettlement
        {
            PeriodId = periodId,
            PayerMemberId = payerMemberId,
            ReceiverMemberId = receiverMemberId,
            SettlementDate = settlementDate,
            Amount = amount,
            Description = description,
            CreatedBy = actorUserId
        };

        _dbContext.MemberTransferSettlements.Add(settlement);
        await _dbContext.SaveChangesAsync(cancellationToken);

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(MemberTransferSettlement),
            settlement.Id,
            "Created",
            oldValues: null,
            newValues: AuditValues(settlement));

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ManagementResult<SettlementResponse>.Success(
            ToResponse(settlement, period.Name, payerMember.FullName, receiverMember.FullName));
    }

    public async Task<ManagementResult<PagedResult<SettlementResponse>>> GetPageAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateFilters(periodId, memberId, fromDate, toDate);
        if (validationMessage is not null)
        {
            return ManagementResult<PagedResult<SettlementResponse>>.Failure(
                ManagementErrorCode.Validation,
                validationMessage);
        }

        if (periodId.HasValue && !await _dbContext.AccountingPeriods.AsNoTracking()
                .AnyAsync(period => period.Id == periodId.Value, cancellationToken))
        {
            return ManagementResult<PagedResult<SettlementResponse>>.Failure(
                ManagementErrorCode.NotFound,
                "Accounting period was not found.");
        }

        if (memberId.HasValue && !await _dbContext.Members.AsNoTracking()
                .AnyAsync(member => member.Id == memberId.Value, cancellationToken))
        {
            return ManagementResult<PagedResult<SettlementResponse>>.Failure(
                ManagementErrorCode.NotFound,
                "Member was not found.");
        }

        var query = BuildQuery(periodId, memberId, fromDate, toDate);
        return await GetPagedResultAsync(query, pageNumber, pageSize, cancellationToken);
    }

    public async Task<ManagementResult<SettlementResponse>> GetByIdAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var settlement = await _dbContext.MemberTransferSettlements
            .AsNoTracking()
            .Include(entity => entity.Period)
            .Include(entity => entity.PayerMember)
            .Include(entity => entity.ReceiverMember)
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        return settlement is null
            ? NotFound("Settlement was not found.")
            : ManagementResult<SettlementResponse>.Success(
                ToResponse(
                    settlement,
                    settlement.Period.Name,
                    settlement.PayerMember.FullName,
                    settlement.ReceiverMember.FullName));
    }

    public async Task<ManagementResult<PagedResult<SettlementResponse>>> GetMemberPageAsync(
        int actorUserId,
        int? periodId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var memberId = await GetLinkedMemberIdAsync(actorUserId, cancellationToken);
        if (!memberId.HasValue)
        {
            return ManagementResult<PagedResult<SettlementResponse>>.Failure(
                ManagementErrorCode.Forbidden,
                "This account is not linked to a member profile.");
        }

        var validationMessage = ValidateFilters(periodId, memberId.Value, fromDate, toDate);
        if (validationMessage is not null)
        {
            return ManagementResult<PagedResult<SettlementResponse>>.Failure(
                ManagementErrorCode.Validation,
                validationMessage);
        }

        if (periodId.HasValue && !await _dbContext.AccountingPeriods.AsNoTracking()
                .AnyAsync(period => period.Id == periodId.Value, cancellationToken))
        {
            return ManagementResult<PagedResult<SettlementResponse>>.Failure(
                ManagementErrorCode.NotFound,
                "Accounting period was not found.");
        }

        var query = BuildQuery(periodId, memberId.Value, fromDate, toDate);
        return await GetPagedResultAsync(query, pageNumber, pageSize, cancellationToken);
    }

    public async Task<ManagementResult<SettlementResponse>> GetMemberByIdAsync(
        int actorUserId,
        long id,
        CancellationToken cancellationToken = default)
    {
        var memberId = await GetLinkedMemberIdAsync(actorUserId, cancellationToken);
        if (!memberId.HasValue)
        {
            return ManagementResult<SettlementResponse>.Failure(
                ManagementErrorCode.Forbidden,
                "This account is not linked to a member profile.");
        }

        var settlement = await _dbContext.MemberTransferSettlements
            .AsNoTracking()
            .Include(entity => entity.Period)
            .Include(entity => entity.PayerMember)
            .Include(entity => entity.ReceiverMember)
            .SingleOrDefaultAsync(
                entity => entity.Id == id &&
                          (entity.PayerMemberId == memberId.Value ||
                           entity.ReceiverMemberId == memberId.Value),
                cancellationToken);

        return settlement is null
            ? NotFound("Settlement was not found.")
            : ManagementResult<SettlementResponse>.Success(
                ToResponse(
                    settlement,
                    settlement.Period.Name,
                    settlement.PayerMember.FullName,
                    settlement.ReceiverMember.FullName));
    }

    public async Task<ManagementResult<SettlementResponse>> UpdateAsync(
        long id,
        UpdateSettlementRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateFields(
            request.PeriodId,
            request.PayerMemberId,
            request.ReceiverMemberId,
            request.SettlementDate,
            request.Amount,
            request.Description,
            out var targetPeriodId,
            out var payerMemberId,
            out var receiverMemberId,
            out var settlementDate,
            out var amount,
            out var description);

        if (validationMessage is not null)
        {
            return Validation(validationMessage);
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var settlement = await _dbContext.MemberTransferSettlements
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        if (settlement is null)
        {
            return NotFound("Settlement was not found.");
        }

        var periodIds = new[] { settlement.PeriodId, targetPeriodId }.Distinct().ToArray();
        var periods = await _dbContext.AccountingPeriods
            .Where(period => periodIds.Contains(period.Id))
            .ToListAsync(cancellationToken);

        var sourcePeriod = periods.SingleOrDefault(period => period.Id == settlement.PeriodId);
        var targetPeriod = periods.SingleOrDefault(period => period.Id == targetPeriodId);

        if (sourcePeriod is null || targetPeriod is null)
        {
            return NotFound("The source or target accounting period was not found.");
        }

        if (sourcePeriod.Status != OpenPeriodStatus || targetPeriod.Status != OpenPeriodStatus)
        {
            return Conflict("A settlement can only be changed when both its current and target periods are Open.");
        }

        if (!IsDateWithinPeriod(settlementDate, targetPeriod))
        {
            return Validation("SettlementDate must be on or after StartDate and earlier than the target period's exclusive EndDate.");
        }

        var members = await _dbContext.Members
            .AsNoTracking()
            .Where(member => member.Id == payerMemberId || member.Id == receiverMemberId)
            .ToDictionaryAsync(member => member.Id, cancellationToken);

        if (!members.TryGetValue(payerMemberId, out var payerMember) ||
            !members.TryGetValue(receiverMemberId, out var receiverMember))
        {
            return NotFound("The payer or receiver member was not found.");
        }

        if (!await AreBothMembersInSnapshotAsync(
                targetPeriodId,
                payerMemberId,
                receiverMemberId,
                cancellationToken))
        {
            return Validation("Both payer and receiver must be included in the target period's share snapshot.");
        }

        var oldValues = AuditValues(settlement);
        settlement.PeriodId = targetPeriodId;
        settlement.PayerMemberId = payerMemberId;
        settlement.ReceiverMemberId = receiverMemberId;
        settlement.SettlementDate = settlementDate;
        settlement.Amount = amount;
        settlement.Description = description;
        settlement.UpdatedAt = DateTime.UtcNow;

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(MemberTransferSettlement),
            settlement.Id,
            "Updated",
            oldValues,
            AuditValues(settlement));

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ManagementResult<SettlementResponse>.Success(
            ToResponse(settlement, targetPeriod.Name, payerMember.FullName, receiverMember.FullName));
    }

    private IQueryable<MemberTransferSettlement> BuildQuery(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate)
    {
        var query = _dbContext.MemberTransferSettlements
            .AsNoTracking()
            .AsQueryable();

        if (periodId.HasValue)
        {
            query = query.Where(settlement => settlement.PeriodId == periodId.Value);
        }

        if (memberId.HasValue)
        {
            query = query.Where(settlement =>
                settlement.PayerMemberId == memberId.Value ||
                settlement.ReceiverMemberId == memberId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(settlement => settlement.SettlementDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(settlement => settlement.SettlementDate <= toDate.Value);
        }

        return query;
    }

    private async Task<ManagementResult<PagedResult<SettlementResponse>>> GetPagedResultAsync(
        IQueryable<MemberTransferSettlement> query,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(settlement => settlement.SettlementDate)
            .ThenByDescending(settlement => settlement.Id)
            .Skip(checked((pageNumber - 1) * pageSize))
            .Take(pageSize)
            .Select(settlement => new
            {
                settlement.Id,
                settlement.PeriodId,
                PeriodName = settlement.Period.Name,
                settlement.PayerMemberId,
                PayerMemberName = settlement.PayerMember.FullName,
                settlement.ReceiverMemberId,
                ReceiverMemberName = settlement.ReceiverMember.FullName,
                settlement.Amount,
                settlement.SettlementDate,
                settlement.Description,
                settlement.CreatedBy,
                settlement.CreatedAt,
                settlement.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return ManagementResult<PagedResult<SettlementResponse>>.Success(
            new PagedResult<SettlementResponse>(
                rows.Select(row => new SettlementResponse(
                    row.Id,
                    row.PeriodId,
                    row.PeriodName,
                    row.PayerMemberId,
                    row.PayerMemberName,
                    row.ReceiverMemberId,
                    row.ReceiverMemberName,
                    row.Amount,
                    row.SettlementDate,
                    row.Description,
                    row.CreatedBy,
                    row.CreatedAt,
                    row.UpdatedAt)).ToArray(),
                pageNumber,
                pageSize,
                totalCount));
    }

    private async Task<int?> GetLinkedMemberIdAsync(
        int actorUserId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == actorUserId)
            .Select(user => user.MemberId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    private async Task<bool> AreBothMembersInSnapshotAsync(
        int periodId,
        int payerMemberId,
        int receiverMemberId,
        CancellationToken cancellationToken)
    {
        var memberIds = new[] { payerMemberId, receiverMemberId };
        var matchedCount = await _dbContext.PeriodMemberShares
            .AsNoTracking()
            .Where(share => share.PeriodId == periodId && memberIds.Contains(share.MemberId))
            .Select(share => share.MemberId)
            .Distinct()
            .CountAsync(cancellationToken);

        return matchedCount == 2;
    }

    private static string? ValidateFields(
        int? requestedPeriodId,
        int? requestedPayerMemberId,
        int? requestedReceiverMemberId,
        DateOnly? requestedDate,
        decimal? requestedAmount,
        string? requestedDescription,
        out int periodId,
        out int payerMemberId,
        out int receiverMemberId,
        out DateOnly settlementDate,
        out decimal amount,
        out string description)
    {
        periodId = requestedPeriodId.GetValueOrDefault();
        payerMemberId = requestedPayerMemberId.GetValueOrDefault();
        receiverMemberId = requestedReceiverMemberId.GetValueOrDefault();
        settlementDate = requestedDate.GetValueOrDefault();
        amount = requestedAmount.GetValueOrDefault();
        description = requestedDescription?.Trim() ?? string.Empty;

        if (!requestedPeriodId.HasValue || periodId <= 0)
        {
            return "PeriodId is required and must be positive.";
        }

        if (!requestedPayerMemberId.HasValue || payerMemberId <= 0)
        {
            return "PayerMemberId is required and must be positive.";
        }

        if (!requestedReceiverMemberId.HasValue || receiverMemberId <= 0)
        {
            return "ReceiverMemberId is required and must be positive.";
        }

        if (payerMemberId == receiverMemberId)
        {
            return "PayerMemberId and ReceiverMemberId must be different.";
        }

        if (!requestedDate.HasValue)
        {
            return "SettlementDate is required.";
        }

        if (!requestedAmount.HasValue ||
            amount <= 0 ||
            amount > MaximumAmount ||
            decimal.Round(amount, 2, MidpointRounding.ToEven) != amount)
        {
            return "Amount must be greater than zero, have at most two decimal places, and fit decimal(18,2).";
        }

        if (string.IsNullOrWhiteSpace(description) || description.Length > 300)
        {
            return "Description is required and must not exceed 300 characters.";
        }

        return null;
    }

    private static string? ValidateFilters(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate)
    {
        if (periodId.HasValue && periodId.Value <= 0)
        {
            return "periodId must be positive when supplied.";
        }

        if (memberId.HasValue && memberId.Value <= 0)
        {
            return "memberId must be positive when supplied.";
        }

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            return "fromDate must be earlier than or equal to toDate.";
        }

        return null;
    }

    private static bool IsDateWithinPeriod(DateOnly date, AccountingPeriod period)
    {
        return date >= period.StartDate && date < period.EndDate;
    }

    private static object AuditValues(MemberTransferSettlement settlement) => new
    {
        settlement.Id,
        settlement.PeriodId,
        settlement.PayerMemberId,
        settlement.ReceiverMemberId,
        settlement.SettlementDate,
        settlement.Amount,
        settlement.Description
    };

    private static SettlementResponse ToResponse(
        MemberTransferSettlement settlement,
        string periodName,
        string payerMemberName,
        string receiverMemberName)
    {
        return new SettlementResponse(
            settlement.Id,
            settlement.PeriodId,
            periodName,
            settlement.PayerMemberId,
            payerMemberName,
            settlement.ReceiverMemberId,
            receiverMemberName,
            settlement.Amount,
            settlement.SettlementDate,
            settlement.Description,
            settlement.CreatedBy,
            settlement.CreatedAt,
            settlement.UpdatedAt);
    }

    private static ManagementResult<SettlementResponse> Validation(string message) =>
        ManagementResult<SettlementResponse>.Failure(ManagementErrorCode.Validation, message);

    private static ManagementResult<SettlementResponse> Conflict(string message) =>
        ManagementResult<SettlementResponse>.Failure(ManagementErrorCode.Conflict, message);

    private static ManagementResult<SettlementResponse> NotFound(string message) =>
        ManagementResult<SettlementResponse>.Failure(ManagementErrorCode.NotFound, message);
}
