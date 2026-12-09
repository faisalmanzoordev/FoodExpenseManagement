#nullable enable

using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.DTOs.PeriodAdjustments;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodExpenseManagement.Infrastructure.Services;

public sealed class PeriodAdjustmentManagementService : IPeriodAdjustmentManagementService
{
    private const byte CreditType = 0;
    private const byte DebitType = 1;
    private const byte OpenPeriodStatus = 1;
    private const decimal MaximumAmount = 9999999999999999.99m;

    private readonly ApplicationDbContext _dbContext;

    public PeriodAdjustmentManagementService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ManagementResult<PeriodAdjustmentResponse>> CreateAsync(
        CreatePeriodAdjustmentRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateFields(
            request.PeriodId,
            request.MemberId,
            request.AdjustmentDate,
            request.Type,
            request.Amount,
            request.Reason,
            out var periodId,
            out var memberId,
            out var adjustmentDate,
            out var adjustmentType,
            out var amount,
            out var reason);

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
            return Conflict("Adjustments can only be recorded while the accounting period is Open.");
        }

        if (!IsDateWithinPeriod(adjustmentDate, period))
        {
            return Validation("AdjustmentDate must be on or after StartDate and earlier than the period's exclusive EndDate.");
        }

        var member = await _dbContext.Members
            .AsNoTracking()
            .SingleOrDefaultAsync(entity => entity.Id == memberId, cancellationToken);

        if (member is null)
        {
            return NotFound("Member was not found.");
        }

        if (!await IsMemberInPeriodSnapshotAsync(periodId, memberId, cancellationToken))
        {
            return Validation("The member is not included in this period's share snapshot.");
        }

        var adjustment = new PeriodAdjustment
        {
            PeriodId = periodId,
            MemberId = memberId,
            AdjustmentDate = adjustmentDate,
            AdjustmentType = adjustmentType,
            Amount = amount,
            Description = reason,
            CreatedBy = actorUserId
        };

        _dbContext.PeriodAdjustments.Add(adjustment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(PeriodAdjustment),
            adjustment.Id,
            "Created",
            oldValues: null,
            newValues: new
            {
                adjustment.Id,
                adjustment.PeriodId,
                adjustment.MemberId,
                adjustment.AdjustmentDate,
                Type = TypeName(adjustment.AdjustmentType),
                adjustment.Amount,
                Reason = adjustment.Description
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ManagementResult<PeriodAdjustmentResponse>.Success(
            ToResponse(adjustment, period.Name, member.FullName));
    }

    public async Task<ManagementResult<PagedResult<PeriodAdjustmentResponse>>> GetPageAsync(
        int? periodId,
        int? memberId,
        string? type,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateFilters(
            periodId,
            memberId,
            type,
            fromDate,
            toDate,
            out var adjustmentType);

        if (validationMessage is not null)
        {
            return ManagementResult<PagedResult<PeriodAdjustmentResponse>>.Failure(
                ManagementErrorCode.Validation,
                validationMessage);
        }

        if (periodId.HasValue && !await _dbContext.AccountingPeriods.AsNoTracking()
                .AnyAsync(period => period.Id == periodId.Value, cancellationToken))
        {
            return ManagementResult<PagedResult<PeriodAdjustmentResponse>>.Failure(
                ManagementErrorCode.NotFound,
                "Accounting period was not found.");
        }

        if (memberId.HasValue && !await _dbContext.Members.AsNoTracking()
                .AnyAsync(member => member.Id == memberId.Value, cancellationToken))
        {
            return ManagementResult<PagedResult<PeriodAdjustmentResponse>>.Failure(
                ManagementErrorCode.NotFound,
                "Member was not found.");
        }

        var query = _dbContext.PeriodAdjustments.AsNoTracking().AsQueryable();

        if (periodId.HasValue)
        {
            query = query.Where(adjustment => adjustment.PeriodId == periodId.Value);
        }

        if (memberId.HasValue)
        {
            query = query.Where(adjustment => adjustment.MemberId == memberId.Value);
        }

        if (adjustmentType.HasValue)
        {
            query = query.Where(adjustment => adjustment.AdjustmentType == adjustmentType.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(adjustment =>
                adjustment.AdjustmentDate.HasValue &&
                adjustment.AdjustmentDate.Value >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(adjustment =>
                adjustment.AdjustmentDate.HasValue &&
                adjustment.AdjustmentDate.Value <= toDate.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(adjustment => adjustment.AdjustmentDate)
            .ThenByDescending(adjustment => adjustment.Id)
            .Skip(checked((pageNumber - 1) * pageSize))
            .Take(pageSize)
            .Select(adjustment => new
            {
                adjustment.Id,
                adjustment.PeriodId,
                PeriodName = adjustment.Period.Name,
                adjustment.MemberId,
                MemberName = adjustment.Member == null ? null : adjustment.Member.FullName,
                adjustment.AdjustmentDate,
                adjustment.AdjustmentType,
                adjustment.Amount,
                Reason = adjustment.Description,
                adjustment.CreatedBy,
                adjustment.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var result = new PagedResult<PeriodAdjustmentResponse>(
            rows.Select(row => new PeriodAdjustmentResponse(
                row.Id,
                row.PeriodId,
                row.PeriodName,
                row.MemberId,
                row.MemberName,
                row.AdjustmentDate,
                TypeName(row.AdjustmentType),
                row.Amount,
                row.Reason,
                row.CreatedBy,
                row.CreatedAt)).ToArray(),
            pageNumber,
            pageSize,
            totalCount);

        return ManagementResult<PagedResult<PeriodAdjustmentResponse>>.Success(result);
    }

    public async Task<ManagementResult<PeriodAdjustmentResponse>> GetByIdAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var adjustment = await _dbContext.PeriodAdjustments
            .AsNoTracking()
            .Include(entity => entity.Period)
            .Include(entity => entity.Member)
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        return adjustment is null
            ? NotFound("Period adjustment was not found.")
            : ManagementResult<PeriodAdjustmentResponse>.Success(
                ToResponse(
                    adjustment,
                    adjustment.Period.Name,
                    adjustment.Member?.FullName));
    }

    public async Task<ManagementResult<PeriodAdjustmentResponse>> UpdateAsync(
        long id,
        UpdatePeriodAdjustmentRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateFields(
            request.PeriodId,
            request.MemberId,
            request.AdjustmentDate,
            request.Type,
            request.Amount,
            request.Reason,
            out var targetPeriodId,
            out var targetMemberId,
            out var adjustmentDate,
            out var adjustmentType,
            out var amount,
            out var reason);

        if (validationMessage is not null)
        {
            return Validation(validationMessage);
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var adjustment = await _dbContext.PeriodAdjustments
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        if (adjustment is null)
        {
            return NotFound("Period adjustment was not found.");
        }

        var periodIds = new[] { adjustment.PeriodId, targetPeriodId }.Distinct().ToArray();
        var periods = await _dbContext.AccountingPeriods
            .Where(period => periodIds.Contains(period.Id))
            .ToListAsync(cancellationToken);

        var sourcePeriod = periods.SingleOrDefault(period => period.Id == adjustment.PeriodId);
        var targetPeriod = periods.SingleOrDefault(period => period.Id == targetPeriodId);

        if (sourcePeriod is null || targetPeriod is null)
        {
            return NotFound("The source or target accounting period was not found.");
        }

        if (sourcePeriod.Status != OpenPeriodStatus || targetPeriod.Status != OpenPeriodStatus)
        {
            return Conflict("An adjustment can only be changed when both its current and target periods are Open.");
        }

        if (!IsDateWithinPeriod(adjustmentDate, targetPeriod))
        {
            return Validation("AdjustmentDate must be on or after StartDate and earlier than the target period's exclusive EndDate.");
        }

        var member = await _dbContext.Members
            .AsNoTracking()
            .SingleOrDefaultAsync(entity => entity.Id == targetMemberId, cancellationToken);

        if (member is null)
        {
            return NotFound("Member was not found.");
        }

        if (!await IsMemberInPeriodSnapshotAsync(targetPeriodId, targetMemberId, cancellationToken))
        {
            return Validation("The member is not included in the target period's share snapshot.");
        }

        var oldValues = new
        {
            adjustment.PeriodId,
            adjustment.MemberId,
            adjustment.AdjustmentDate,
            Type = TypeName(adjustment.AdjustmentType),
            adjustment.Amount,
            Reason = adjustment.Description
        };

        adjustment.PeriodId = targetPeriodId;
        adjustment.MemberId = targetMemberId;
        adjustment.AdjustmentDate = adjustmentDate;
        adjustment.AdjustmentType = adjustmentType;
        adjustment.Amount = amount;
        adjustment.Description = reason;

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(PeriodAdjustment),
            adjustment.Id,
            "Updated",
            oldValues,
            new
            {
                adjustment.PeriodId,
                adjustment.MemberId,
                adjustment.AdjustmentDate,
                Type = TypeName(adjustment.AdjustmentType),
                adjustment.Amount,
                Reason = adjustment.Description
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ManagementResult<PeriodAdjustmentResponse>.Success(
            ToResponse(adjustment, targetPeriod.Name, member.FullName));
    }

    private async Task<bool> IsMemberInPeriodSnapshotAsync(
        int periodId,
        int memberId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.PeriodMemberShares
            .AsNoTracking()
            .AnyAsync(
                share => share.PeriodId == periodId && share.MemberId == memberId,
                cancellationToken);
    }

    private static string? ValidateFields(
        int? requestedPeriodId,
        int? requestedMemberId,
        DateOnly? requestedDate,
        string? requestedType,
        decimal? requestedAmount,
        string? requestedReason,
        out int periodId,
        out int memberId,
        out DateOnly adjustmentDate,
        out byte adjustmentType,
        out decimal amount,
        out string reason)
    {
        periodId = requestedPeriodId.GetValueOrDefault();
        memberId = requestedMemberId.GetValueOrDefault();
        adjustmentDate = requestedDate.GetValueOrDefault();
        amount = requestedAmount.GetValueOrDefault();
        reason = requestedReason?.Trim() ?? string.Empty;
        adjustmentType = 0;

        if (!requestedPeriodId.HasValue || periodId <= 0)
        {
            return "PeriodId is required and must be positive.";
        }

        if (!requestedMemberId.HasValue || memberId <= 0)
        {
            return "MemberId is required and must be positive.";
        }

        if (!requestedDate.HasValue)
        {
            return "AdjustmentDate is required.";
        }

        if (!TryParseType(requestedType, out adjustmentType))
        {
            return "Type must be either Credit or Debit.";
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 300)
        {
            return "Reason is required and must not exceed 300 characters.";
        }

        if (!requestedAmount.HasValue ||
            amount <= 0 ||
            amount > MaximumAmount ||
            decimal.Round(amount, 2, MidpointRounding.ToEven) != amount)
        {
            return "Amount must be greater than zero, have at most two decimal places, and fit decimal(18,2).";
        }

        return null;
    }

    private static string? ValidateFilters(
        int? periodId,
        int? memberId,
        string? requestedType,
        DateOnly? fromDate,
        DateOnly? toDate,
        out byte? adjustmentType)
    {
        adjustmentType = null;

        if (periodId.HasValue && periodId.Value <= 0)
        {
            return "periodId must be positive when supplied.";
        }

        if (memberId.HasValue && memberId.Value <= 0)
        {
            return "memberId must be positive when supplied.";
        }

        if (requestedType is not null)
        {
            if (!TryParseType(requestedType, out var parsed))
            {
                return "type must be either Credit or Debit.";
            }

            adjustmentType = parsed;
        }

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            return "fromDate must be earlier than or equal to toDate.";
        }

        return null;
    }

    private static bool TryParseType(string? requestedType, out byte adjustmentType)
    {
        if (string.Equals(requestedType?.Trim(), "Credit", StringComparison.OrdinalIgnoreCase))
        {
            adjustmentType = CreditType;
            return true;
        }

        if (string.Equals(requestedType?.Trim(), "Debit", StringComparison.OrdinalIgnoreCase))
        {
            adjustmentType = DebitType;
            return true;
        }

        adjustmentType = 0;
        return false;
    }

    private static string TypeName(byte adjustmentType) => adjustmentType switch
    {
        CreditType => "Credit",
        DebitType => "Debit",
        _ => "Unknown"
    };

    private static bool IsDateWithinPeriod(DateOnly date, AccountingPeriod period)
    {
        return date >= period.StartDate && date < period.EndDate;
    }

    private static PeriodAdjustmentResponse ToResponse(
        PeriodAdjustment adjustment,
        string periodName,
        string? memberName)
    {
        return new PeriodAdjustmentResponse(
            adjustment.Id,
            adjustment.PeriodId,
            periodName,
            adjustment.MemberId,
            memberName,
            adjustment.AdjustmentDate,
            TypeName(adjustment.AdjustmentType),
            adjustment.Amount,
            adjustment.Description,
            adjustment.CreatedBy,
            adjustment.CreatedAt);
    }

    private static ManagementResult<PeriodAdjustmentResponse> Validation(string message) =>
        ManagementResult<PeriodAdjustmentResponse>.Failure(ManagementErrorCode.Validation, message);

    private static ManagementResult<PeriodAdjustmentResponse> Conflict(string message) =>
        ManagementResult<PeriodAdjustmentResponse>.Failure(ManagementErrorCode.Conflict, message);

    private static ManagementResult<PeriodAdjustmentResponse> NotFound(string message) =>
        ManagementResult<PeriodAdjustmentResponse>.Failure(ManagementErrorCode.NotFound, message);
}
