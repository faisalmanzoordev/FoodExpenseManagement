#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Accounting;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodExpenseManagement.Infrastructure.Services;

public sealed class AccountingCalculationService : IAccountingCalculationService
{
    private const byte OpenPeriodStatus = 1;
    private const byte ClosedPeriodStatus = 2;
    private const byte CreditType = 0;
    private const byte DebitType = 1;
    private const string RoundingPolicy =
        "Largest remainder in minor units; fractional cents descending, ties by ascending MemberId.";

    private readonly ApplicationDbContext _dbContext;

    public AccountingCalculationService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ManagementResult<PeriodAccountingSummaryResponse>> GetPeriodSummaryAsync(
        int periodId,
        CancellationToken cancellationToken = default)
    {
        if (periodId <= 0)
        {
            return ManagementResult<PeriodAccountingSummaryResponse>.Failure(
                ManagementErrorCode.Validation,
                "periodId must be positive.");
        }

        var period = await _dbContext.AccountingPeriods
            .AsNoTracking()
            .SingleOrDefaultAsync(entity => entity.Id == periodId, cancellationToken);

        if (period is null)
        {
            return ManagementResult<PeriodAccountingSummaryResponse>.Failure(
                ManagementErrorCode.NotFound,
                "Accounting period was not found.");
        }

        if (period.Status != OpenPeriodStatus && period.Status != ClosedPeriodStatus)
        {
            return ManagementResult<PeriodAccountingSummaryResponse>.Failure(
                ManagementErrorCode.Conflict,
                "Accounting can be calculated only for Open or Closed periods.");
        }

        var snapshots = await _dbContext.PeriodMemberShares
            .AsNoTracking()
            .Include(share => share.Member)
            .Where(share => share.PeriodId == periodId)
            .OrderBy(share => share.MemberId)
            .ToListAsync(cancellationToken);

        if (snapshots.Count == 0)
        {
            return ManagementResult<PeriodAccountingSummaryResponse>.Failure(
                ManagementErrorCode.Validation,
                "The period has no member share snapshots and cannot be calculated.");
        }

        var snapshotShareUnits = snapshots.Sum(share => share.ShareWeight);
        if (snapshotShareUnits <= 0 || snapshots.Any(share => share.ShareWeight <= 0))
        {
            return ManagementResult<PeriodAccountingSummaryResponse>.Failure(
                ManagementErrorCode.Validation,
                "Every snapshotted member must have a positive share weight and total share units must be greater than zero.");
        }

        // The member rows are the authoritative historical snapshot. When the
        // denormalized period total is present, require it to agree with them.
        if (period.TotalShareUnits > 0 && period.TotalShareUnits != snapshotShareUnits)
        {
            return ManagementResult<PeriodAccountingSummaryResponse>.Failure(
                ManagementErrorCode.Conflict,
                "The stored total share units do not match the period's member share snapshots.");
        }

        var totalShareUnits = snapshotShareUnits;

        var totalExpenses = await _dbContext.DailyExpenses
            .AsNoTracking()
            .Where(expense => expense.PeriodId == periodId)
            .SumAsync(expense => (decimal?)expense.Amount, cancellationToken) ?? 0m;

        var totalCredits = await _dbContext.PeriodAdjustments
            .AsNoTracking()
            .Where(adjustment =>
                adjustment.PeriodId == periodId &&
                adjustment.AdjustmentType == CreditType)
            .SumAsync(adjustment => (decimal?)adjustment.Amount, cancellationToken) ?? 0m;

        var totalDebits = await _dbContext.PeriodAdjustments
            .AsNoTracking()
            .Where(adjustment =>
                adjustment.PeriodId == periodId &&
                adjustment.AdjustmentType == DebitType)
            .SumAsync(adjustment => (decimal?)adjustment.Amount, cancellationToken) ?? 0m;

        var netSharedExpense = totalExpenses - totalCredits + totalDebits;
        var baseShareValue = netSharedExpense / totalShareUnits;

        var contributionRows = await _dbContext.MemberContributions
            .AsNoTracking()
            .Where(contribution => contribution.PeriodId == periodId)
            .GroupBy(contribution => contribution.MemberId)
            .Select(group => new
            {
                MemberId = group.Key,
                Total = group.Sum(contribution => contribution.Amount)
            })
            .ToListAsync(cancellationToken);

        var snapshotMemberIds = snapshots
            .Select(share => share.MemberId)
            .ToHashSet();

        if (contributionRows.Any(row => !snapshotMemberIds.Contains(row.MemberId)))
        {
            return ManagementResult<PeriodAccountingSummaryResponse>.Failure(
                ManagementErrorCode.Validation,
                "The period contains contributions for members outside its saved share snapshot.");
        }

        var contributionTotals = contributionRows
            .ToDictionary(row => row.MemberId, row => row.Total);

        var allocations = AllocateShares(netSharedExpense, baseShareValue, totalShareUnits, snapshots);
        if (allocations is null)
        {
            return ManagementResult<PeriodAccountingSummaryResponse>.Failure(
                ManagementErrorCode.Validation,
                "The monetary total is outside the supported range for deterministic cent allocation.");
        }

        var memberLines = snapshots.Select(snapshot =>
        {
            var contributionTotal = contributionTotals.GetValueOrDefault(snapshot.MemberId, 0m);
            var allocation = allocations[snapshot.MemberId];
            var balance = contributionTotal - allocation.ShareAmount;

            return new MemberAccountingLineResponse(
                snapshot.MemberId,
                snapshot.Member.FullName,
                snapshot.ShareWeight,
                allocation.UnroundedShareAmount,
                allocation.ShareAmount,
                allocation.RoundingAdjustment,
                contributionTotal,
                balance,
                BalanceMeaning(balance));
        }).ToArray();

        var totalContributions = memberLines.Sum(member => member.ContributionTotal);
        var totalReceivable = memberLines
            .Where(member => member.Balance > 0)
            .Sum(member => member.Balance);
        var totalPayable = memberLines
            .Where(member => member.Balance < 0)
            .Sum(member => -member.Balance);

        var adjustmentRows = await _dbContext.PeriodAdjustments
            .AsNoTracking()
            .Include(adjustment => adjustment.Member)
            .Where(adjustment => adjustment.PeriodId == periodId)
            .OrderBy(adjustment => adjustment.AdjustmentDate)
            .ThenBy(adjustment => adjustment.Id)
            .ToListAsync(cancellationToken);

        var adjustmentDetails = adjustmentRows
            .Select(adjustment => new PeriodAdjustmentCalculationDetailResponse(
                adjustment.Id,
                adjustment.MemberId,
                adjustment.Member?.FullName,
                adjustment.AdjustmentDate,
                TypeName(adjustment.AdjustmentType),
                adjustment.Amount,
                adjustment.Description))
            .ToArray();

        var response = new PeriodAccountingSummaryResponse(
            period.Id,
            period.Name,
            period.StartDate,
            period.EndDate,
            StatusName(period.Status),
            totalExpenses,
            totalCredits,
            totalDebits,
            netSharedExpense,
            totalShareUnits,
            baseShareValue,
            totalContributions,
            totalReceivable,
            totalPayable,
            RoundingPolicy,
            adjustmentDetails,
            memberLines);

        return ManagementResult<PeriodAccountingSummaryResponse>.Success(response);
    }

    public async Task<ManagementResult<MemberAccountingResponse>> GetMyPeriodAccountingAsync(
        int periodId,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var memberId = await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == actorUserId)
            .Select(user => user.MemberId)
            .SingleOrDefaultAsync(cancellationToken);

        if (!memberId.HasValue)
        {
            return ManagementResult<MemberAccountingResponse>.Failure(
                ManagementErrorCode.Forbidden,
                "This account is not linked to a member profile.");
        }

        var summaryResult = await GetPeriodSummaryAsync(periodId, cancellationToken);
        if (!summaryResult.Succeeded)
        {
            return ManagementResult<MemberAccountingResponse>.Failure(
                summaryResult.ErrorCode,
                summaryResult.Message ?? "The accounting summary could not be calculated.");
        }

        var summary = summaryResult.Value!;
        var ownMemberLine = summary.Members
            .SingleOrDefault(member => member.MemberId == memberId.Value);

        if (ownMemberLine is null)
        {
            return ManagementResult<MemberAccountingResponse>.Failure(
                ManagementErrorCode.NotFound,
                "Your member profile is not included in this period's share snapshot.");
        }

        return ManagementResult<MemberAccountingResponse>.Success(
            new MemberAccountingResponse(
                summary.PeriodId,
                summary.PeriodName,
                summary.StartDate,
                summary.EndDate,
                summary.Status,
                ownMemberLine,
                "Your unrounded share is based on this period's saved share weight. The allocated share uses the period's deterministic cent-remainder rule. Your balance equals your contribution total minus your allocated share; positive is receivable and negative is payable."));
    }

    private static Dictionary<int, ShareAllocation>? AllocateShares(
        decimal netSharedExpense,
        decimal baseShareValue,
        decimal totalShareUnits,
        IReadOnlyList<PeriodMemberShare> snapshots)
    {
        var negative = netSharedExpense < 0;
        var magnitude = negative ? -netSharedExpense : netSharedExpense;

        // Multiplying into cents is safe only while the value remains representable
        // by System.Decimal; report a validation result instead of losing precision.
        if (magnitude > decimal.MaxValue / 100m)
        {
            return null;
        }

        var targetCents = magnitude * 100m;
        if (targetCents != decimal.Truncate(targetCents))
        {
            return null;
        }

        var parts = snapshots.Select(snapshot =>
        {
            var unroundedShare = baseShareValue * snapshot.ShareWeight;
            var magnitudeShare = negative ? -unroundedShare : unroundedShare;
            var rawCents = magnitudeShare * 100m;
            var floorCents = decimal.Floor(rawCents);

            return new ShareAllocationPart(
                snapshot.MemberId,
                unroundedShare,
                floorCents,
                rawCents - floorCents);
        }).ToArray();

        var remainingCents = targetCents - parts.Sum(part => part.FloorCents);
        if (remainingCents < 0 ||
            remainingCents > parts.Length ||
            remainingCents != decimal.Truncate(remainingCents))
        {
            return null;
        }

        var extraCentsCount = decimal.ToInt32(remainingCents);
        var extraCentsForMembers = parts
            .OrderByDescending(part => part.FractionalCents)
            .ThenBy(part => part.MemberId)
            .Take(extraCentsCount)
            .Select(part => part.MemberId)
            .ToHashSet();

        var sign = negative ? -1m : 1m;
        var result = new Dictionary<int, ShareAllocation>(parts.Length);

        foreach (var part in parts)
        {
            var allocatedCents = part.FloorCents +
                                 (extraCentsForMembers.Contains(part.MemberId) ? 1m : 0m);
            var shareAmount = sign * (allocatedCents / 100m);

            result.Add(
                part.MemberId,
                new ShareAllocation(
                    part.UnroundedShareAmount,
                    shareAmount,
                    shareAmount - part.UnroundedShareAmount));
        }

        return result;
    }

    private static string StatusName(byte status) => status switch
    {
        OpenPeriodStatus => "Open",
        ClosedPeriodStatus => "Closed",
        _ => "Unknown"
    };

    private static string TypeName(byte adjustmentType) => adjustmentType switch
    {
        CreditType => "Credit",
        DebitType => "Debit",
        _ => "Unknown"
    };

    private static string BalanceMeaning(decimal balance) => balance switch
    {
        > 0 => "Receivable",
        < 0 => "Payable",
        _ => "Settled"
    };

    private sealed record ShareAllocationPart(
        int MemberId,
        decimal UnroundedShareAmount,
        decimal FloorCents,
        decimal FractionalCents);

    private sealed record ShareAllocation(
        decimal UnroundedShareAmount,
        decimal ShareAmount,
        decimal RoundingAdjustment);
}
