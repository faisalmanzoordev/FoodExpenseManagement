#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Accounting;
using FoodExpenseManagement.Application.DTOs.Contributions;
using FoodExpenseManagement.Application.DTOs.Dashboard;
using FoodExpenseManagement.Application.DTOs.DailyExpenses;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.DTOs.Reports;
using FoodExpenseManagement.Application.DTOs.Settlements;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodExpenseManagement.Infrastructure.Services;

public sealed class DashboardService : IDashboardService
{
    private const byte OpenPeriodStatus = 1;
    private const byte ClosedPeriodStatus = 2;
    private const int RecentItemCount = 10;
    private const int HistoricalPeriodCount = 12;

    private readonly ApplicationDbContext _dbContext;
    private readonly IAccountingCalculationService _accountingCalculationService;
    private readonly IReportsService _reportsService;
    private readonly IContributionManagementService _contributionManagementService;
    private readonly ISettlementManagementService _settlementManagementService;

    public DashboardService(
        ApplicationDbContext dbContext,
        IAccountingCalculationService accountingCalculationService,
        IReportsService reportsService,
        IContributionManagementService contributionManagementService,
        ISettlementManagementService settlementManagementService)
    {
        _dbContext = dbContext;
        _accountingCalculationService = accountingCalculationService;
        _reportsService = reportsService;
        _contributionManagementService = contributionManagementService;
        _settlementManagementService = settlementManagementService;
    }

    public async Task<ManagementResult<AdminDashboardResponse>> GetAdminDashboardAsync(
        CancellationToken cancellationToken = default)
    {
        var groupSummaryResult = await _reportsService
            .GetGroupFinancialSummaryAsync(cancellationToken);

        if (!groupSummaryResult.Succeeded)
        {
            return CopyFailure<OverallGroupFinancialSummaryResponse, AdminDashboardResponse>(
                groupSummaryResult);
        }

        var currentOpenPeriodId = await _dbContext.AccountingPeriods
            .AsNoTracking()
            .Where(period => period.Status == OpenPeriodStatus)
            .OrderByDescending(period => period.StartDate)
            .ThenByDescending(period => period.Id)
            .Select(period => (int?)period.Id)
            .FirstOrDefaultAsync(cancellationToken);

        PeriodAccountingSummaryResponse? currentOpenPeriodSummary = null;
        if (currentOpenPeriodId.HasValue)
        {
            var openSummaryResult = await _accountingCalculationService
                .GetPeriodSummaryAsync(currentOpenPeriodId.Value, cancellationToken);

            if (!openSummaryResult.Succeeded)
            {
                return CopyFailure<PeriodAccountingSummaryResponse, AdminDashboardResponse>(
                    openSummaryResult);
            }

            currentOpenPeriodSummary = openSummaryResult.Value;
        }

        var recentExpenses = await _dbContext.DailyExpenses
            .AsNoTracking()
            .OrderByDescending(expense => expense.ExpenseDate)
            .ThenByDescending(expense => expense.Id)
            .Take(RecentItemCount)
            .Select(expense => new DailyExpenseResponse(
                expense.Id,
                expense.PeriodId,
                expense.Period.Name,
                expense.ExpenseDate,
                expense.Description,
                expense.Amount,
                expense.CreatedBy,
                expense.CreatedAt,
                expense.UpdatedAt))
            .ToListAsync(cancellationToken);

        var recentContributionsResult = await _contributionManagementService.GetPageAsync(
            periodId: null,
            memberId: null,
            fromDate: null,
            toDate: null,
            pageNumber: 1,
            pageSize: RecentItemCount,
            cancellationToken);

        if (!recentContributionsResult.Succeeded)
        {
            return CopyFailure<PagedResult<ContributionResponse>, AdminDashboardResponse>(
                recentContributionsResult);
        }

        var recentSettlementsResult = await _settlementManagementService.GetPageAsync(
            periodId: null,
            memberId: null,
            fromDate: null,
            toDate: null,
            pageNumber: 1,
            pageSize: RecentItemCount,
            cancellationToken);

        if (!recentSettlementsResult.Succeeded)
        {
            return CopyFailure<PagedResult<SettlementResponse>, AdminDashboardResponse>(
                recentSettlementsResult);
        }

        var groupStatistics = groupSummaryResult.Value!;
        return ManagementResult<AdminDashboardResponse>.Success(
            new AdminDashboardResponse(
                groupStatistics,
                currentOpenPeriodSummary,
                recentExpenses,
                recentContributionsResult.Value!.Items,
                recentSettlementsResult.Value!.Items,
                groupStatistics.Periods.Take(HistoricalPeriodCount).ToArray()));
    }

    public async Task<ManagementResult<MemberDashboardResponse>> GetMemberDashboardAsync(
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
            return ManagementResult<MemberDashboardResponse>.Failure(
                ManagementErrorCode.Forbidden,
                "This account is not linked to a member profile.");
        }

        var memberName = await _dbContext.Members
            .AsNoTracking()
            .Where(member => member.Id == memberId.Value)
            .Select(member => member.FullName)
            .SingleOrDefaultAsync(cancellationToken);

        if (memberName is null)
        {
            return ManagementResult<MemberDashboardResponse>.Failure(
                ManagementErrorCode.Forbidden,
                "This account is not linked to an available member profile.");
        }

        var openPeriodId = await _dbContext.AccountingPeriods
            .AsNoTracking()
            .Where(period => period.Status == OpenPeriodStatus)
            .OrderByDescending(period => period.StartDate)
            .ThenByDescending(period => period.Id)
            .Select(period => (int?)period.Id)
            .FirstOrDefaultAsync(cancellationToken);

        MemberAccountingResponse? currentPeriodSummary = null;
        if (openPeriodId.HasValue)
        {
            var currentResult = await _accountingCalculationService
                .GetMyPeriodAccountingAsync(openPeriodId.Value, actorUserId, cancellationToken);

            if (currentResult.Succeeded)
            {
                currentPeriodSummary = currentResult.Value;
            }
            else if (currentResult.ErrorCode != ManagementErrorCode.NotFound)
            {
                return CopyFailure<MemberAccountingResponse, MemberDashboardResponse>(currentResult);
            }
        }

        var periodIds = await _dbContext.AccountingPeriods
            .AsNoTracking()
            .Where(period => period.Status == OpenPeriodStatus || period.Status == ClosedPeriodStatus)
            .OrderByDescending(period => period.StartDate)
            .ThenByDescending(period => period.Id)
            .Select(period => period.Id)
            .Take(HistoricalPeriodCount)
            .ToListAsync(cancellationToken);

        var historicalSummaries = new List<MemberAccountingResponse>(periodIds.Count);
        foreach (var periodId in periodIds)
        {
            var periodResult = await _accountingCalculationService
                .GetMyPeriodAccountingAsync(periodId, actorUserId, cancellationToken);

            if (periodResult.Succeeded)
            {
                historicalSummaries.Add(periodResult.Value!);
                continue;
            }

            // A member who was not part of a historical snapshot has no member
            // settlement to show for that period; other calculation errors remain visible.
            if (periodResult.ErrorCode != ManagementErrorCode.NotFound)
            {
                return CopyFailure<MemberAccountingResponse, MemberDashboardResponse>(periodResult);
            }
        }

        var recentContributionsResult = await _contributionManagementService.GetMemberPageAsync(
            actorUserId,
            periodId: null,
            fromDate: null,
            toDate: null,
            pageNumber: 1,
            pageSize: RecentItemCount,
            cancellationToken);

        if (!recentContributionsResult.Succeeded)
        {
            return CopyFailure<PagedResult<ContributionResponse>, MemberDashboardResponse>(
                recentContributionsResult);
        }

        var recentSettlementsResult = await _settlementManagementService.GetMemberPageAsync(
            actorUserId,
            periodId: null,
            fromDate: null,
            toDate: null,
            pageNumber: 1,
            pageSize: RecentItemCount,
            cancellationToken);

        if (!recentSettlementsResult.Succeeded)
        {
            return CopyFailure<PagedResult<SettlementResponse>, MemberDashboardResponse>(
                recentSettlementsResult);
        }

        return ManagementResult<MemberDashboardResponse>.Success(
            new MemberDashboardResponse(
                memberId.Value,
                memberName,
                currentPeriodSummary,
                historicalSummaries,
                recentContributionsResult.Value!.Items,
                recentSettlementsResult.Value!.Items));
    }

    private static ManagementResult<TTarget> CopyFailure<TSource, TTarget>(
        ManagementResult<TSource> result)
        where TSource : class
        where TTarget : class =>
        ManagementResult<TTarget>.Failure(
            result.ErrorCode,
            result.Message ?? "The request could not be completed.");
}
