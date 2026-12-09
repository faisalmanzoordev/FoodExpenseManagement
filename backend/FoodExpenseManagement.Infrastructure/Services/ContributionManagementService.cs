#nullable enable

using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Contributions;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodExpenseManagement.Infrastructure.Services;

public sealed class ContributionManagementService : IContributionManagementService
{
    private const byte OpenPeriodStatus = 1;
    private const decimal MaximumAmount = 9999999999999999.99m;

    private readonly ApplicationDbContext _dbContext;

    public ContributionManagementService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ManagementResult<ContributionResponse>> CreateAsync(
        CreateContributionRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateFields(
            request.PeriodId,
            request.MemberId,
            request.ContributionDate,
            request.Amount,
            request.Description,
            out var periodId,
            out var memberId,
            out var contributionDate,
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
            return Conflict("Contributions can only be recorded while the accounting period is Open.");
        }

        if (!IsDateWithinPeriod(contributionDate, period))
        {
            return Validation("ContributionDate must be on or after StartDate and earlier than the period's exclusive EndDate.");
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

        var contribution = new MemberContribution
        {
            PeriodId = periodId,
            MemberId = memberId,
            ContributionDate = contributionDate,
            Amount = amount,
            Remarks = description,
            CreatedBy = actorUserId
        };

        _dbContext.MemberContributions.Add(contribution);
        await _dbContext.SaveChangesAsync(cancellationToken);

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(MemberContribution),
            contribution.Id,
            "Created",
            oldValues: null,
            newValues: new
            {
                contribution.Id,
                contribution.PeriodId,
                contribution.MemberId,
                contribution.ContributionDate,
                contribution.Amount,
                Description = contribution.Remarks
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ManagementResult<ContributionResponse>.Success(
            ToResponse(contribution, period.Name, member.FullName));
    }

    public Task<ManagementResult<PagedResult<ContributionResponse>>> GetPageAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return GetPageCoreAsync(
            periodId,
            memberId,
            fromDate,
            toDate,
            pageNumber,
            pageSize,
            cancellationToken);
    }

    public async Task<ManagementResult<ContributionResponse>> GetByIdAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var contribution = await _dbContext.MemberContributions
            .AsNoTracking()
            .Include(entity => entity.Period)
            .Include(entity => entity.Member)
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        return contribution is null
            ? NotFound("Contribution was not found.")
            : ManagementResult<ContributionResponse>.Success(
                ToResponse(contribution, contribution.Period.Name, contribution.Member.FullName));
    }

    public async Task<ManagementResult<PagedResult<ContributionResponse>>> GetMemberPageAsync(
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
            return ManagementResult<PagedResult<ContributionResponse>>.Failure(
                ManagementErrorCode.Forbidden,
                "This account is not linked to a member profile.");
        }

        return await GetPageCoreAsync(
            periodId,
            memberId.Value,
            fromDate,
            toDate,
            pageNumber,
            pageSize,
            cancellationToken);
    }

    public async Task<ManagementResult<ContributionResponse>> GetMemberByIdAsync(
        int actorUserId,
        long id,
        CancellationToken cancellationToken = default)
    {
        var memberId = await GetLinkedMemberIdAsync(actorUserId, cancellationToken);
        if (!memberId.HasValue)
        {
            return ManagementResult<ContributionResponse>.Failure(
                ManagementErrorCode.Forbidden,
                "This account is not linked to a member profile.");
        }

        var contribution = await _dbContext.MemberContributions
            .AsNoTracking()
            .Include(entity => entity.Period)
            .Include(entity => entity.Member)
            .SingleOrDefaultAsync(
                entity => entity.Id == id && entity.MemberId == memberId.Value,
                cancellationToken);

        return contribution is null
            ? NotFound("Contribution was not found.")
            : ManagementResult<ContributionResponse>.Success(
                ToResponse(contribution, contribution.Period.Name, contribution.Member.FullName));
    }

    public async Task<ManagementResult<ContributionResponse>> UpdateAsync(
        long id,
        UpdateContributionRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateFields(
            request.PeriodId,
            request.MemberId,
            request.ContributionDate,
            request.Amount,
            request.Description,
            out var targetPeriodId,
            out var targetMemberId,
            out var contributionDate,
            out var amount,
            out var description);

        if (validationMessage is not null)
        {
            return Validation(validationMessage);
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var contribution = await _dbContext.MemberContributions
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        if (contribution is null)
        {
            return NotFound("Contribution was not found.");
        }

        var periodIds = new[] { contribution.PeriodId, targetPeriodId }.Distinct().ToArray();
        var periods = await _dbContext.AccountingPeriods
            .Where(period => periodIds.Contains(period.Id))
            .ToListAsync(cancellationToken);

        var sourcePeriod = periods.SingleOrDefault(period => period.Id == contribution.PeriodId);
        var targetPeriod = periods.SingleOrDefault(period => period.Id == targetPeriodId);

        if (sourcePeriod is null || targetPeriod is null)
        {
            return NotFound("The source or target accounting period was not found.");
        }

        if (sourcePeriod.Status != OpenPeriodStatus || targetPeriod.Status != OpenPeriodStatus)
        {
            return Conflict("A contribution can only be changed when both its current and target periods are Open.");
        }

        if (!IsDateWithinPeriod(contributionDate, targetPeriod))
        {
            return Validation("ContributionDate must be on or after StartDate and earlier than the target period's exclusive EndDate.");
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
            contribution.PeriodId,
            contribution.MemberId,
            contribution.ContributionDate,
            contribution.Amount,
            Description = contribution.Remarks
        };

        contribution.PeriodId = targetPeriodId;
        contribution.MemberId = targetMemberId;
        contribution.ContributionDate = contributionDate;
        contribution.Amount = amount;
        contribution.Remarks = description;
        contribution.UpdatedAt = DateTime.UtcNow;

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(MemberContribution),
            contribution.Id,
            "Updated",
            oldValues,
            new
            {
                contribution.PeriodId,
                contribution.MemberId,
                contribution.ContributionDate,
                contribution.Amount,
                Description = contribution.Remarks
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ManagementResult<ContributionResponse>.Success(
            ToResponse(contribution, targetPeriod.Name, member.FullName));
    }

    private async Task<ManagementResult<PagedResult<ContributionResponse>>> GetPageCoreAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var validationMessage = ValidateFilters(periodId, memberId, fromDate, toDate);
        if (validationMessage is not null)
        {
            return ManagementResult<PagedResult<ContributionResponse>>.Failure(
                ManagementErrorCode.Validation,
                validationMessage);
        }

        if (periodId.HasValue && !await _dbContext.AccountingPeriods.AsNoTracking()
                .AnyAsync(period => period.Id == periodId.Value, cancellationToken))
        {
            return ManagementResult<PagedResult<ContributionResponse>>.Failure(
                ManagementErrorCode.NotFound,
                "Accounting period was not found.");
        }

        if (memberId.HasValue && !await _dbContext.Members.AsNoTracking()
                .AnyAsync(member => member.Id == memberId.Value, cancellationToken))
        {
            return ManagementResult<PagedResult<ContributionResponse>>.Failure(
                ManagementErrorCode.NotFound,
                "Member was not found.");
        }

        var query = _dbContext.MemberContributions.AsNoTracking().AsQueryable();

        if (periodId.HasValue)
        {
            query = query.Where(contribution => contribution.PeriodId == periodId.Value);
        }

        if (memberId.HasValue)
        {
            query = query.Where(contribution => contribution.MemberId == memberId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(contribution => contribution.ContributionDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(contribution => contribution.ContributionDate <= toDate.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(contribution => contribution.ContributionDate)
            .ThenByDescending(contribution => contribution.Id)
            .Skip(checked((pageNumber - 1) * pageSize))
            .Take(pageSize)
            .Select(contribution => new
            {
                contribution.Id,
                contribution.PeriodId,
                PeriodName = contribution.Period.Name,
                contribution.MemberId,
                MemberName = contribution.Member.FullName,
                contribution.ContributionDate,
                contribution.Amount,
                Description = contribution.Remarks,
                contribution.CreatedBy,
                contribution.CreatedAt,
                contribution.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        var result = new PagedResult<ContributionResponse>(
            rows.Select(row => new ContributionResponse(
                row.Id,
                row.PeriodId,
                row.PeriodName,
                row.MemberId,
                row.MemberName,
                row.ContributionDate,
                row.Amount,
                row.Description,
                row.CreatedBy,
                row.CreatedAt,
                row.UpdatedAt)).ToArray(),
            pageNumber,
            pageSize,
            totalCount);

        return ManagementResult<PagedResult<ContributionResponse>>.Success(result);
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
        decimal? requestedAmount,
        string? requestedDescription,
        out int periodId,
        out int memberId,
        out DateOnly contributionDate,
        out decimal amount,
        out string? description)
    {
        periodId = requestedPeriodId.GetValueOrDefault();
        memberId = requestedMemberId.GetValueOrDefault();
        contributionDate = requestedDate.GetValueOrDefault();
        amount = requestedAmount.GetValueOrDefault();
        description = NormalizeOptionalDescription(requestedDescription);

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
            return "ContributionDate is required.";
        }

        if (requestedDescription is not null && requestedDescription.Trim().Length > 250)
        {
            return "Description must not exceed 250 characters.";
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

    private static string? NormalizeOptionalDescription(string? description)
    {
        if (description is null)
        {
            return null;
        }

        var trimmed = description.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }

    private static bool IsDateWithinPeriod(DateOnly date, AccountingPeriod period)
    {
        return date >= period.StartDate && date < period.EndDate;
    }

    private static ContributionResponse ToResponse(
        MemberContribution contribution,
        string periodName,
        string memberName)
    {
        return new ContributionResponse(
            contribution.Id,
            contribution.PeriodId,
            periodName,
            contribution.MemberId,
            memberName,
            contribution.ContributionDate,
            contribution.Amount,
            contribution.Remarks,
            contribution.CreatedBy,
            contribution.CreatedAt,
            contribution.UpdatedAt);
    }

    private static ManagementResult<ContributionResponse> Validation(string message) =>
        ManagementResult<ContributionResponse>.Failure(ManagementErrorCode.Validation, message);

    private static ManagementResult<ContributionResponse> Conflict(string message) =>
        ManagementResult<ContributionResponse>.Failure(ManagementErrorCode.Conflict, message);

    private static ManagementResult<ContributionResponse> NotFound(string message) =>
        ManagementResult<ContributionResponse>.Failure(ManagementErrorCode.NotFound, message);
}
