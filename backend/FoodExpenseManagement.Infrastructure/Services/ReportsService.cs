#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ClosedXML.Excel;
using FoodExpenseManagement.Application.DTOs.Accounting;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.DTOs.Reports;
using FoodExpenseManagement.Application.DTOs.Settlements;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodExpenseManagement.Infrastructure.Services;

public sealed class ReportsService : IReportsService
{
    private const byte OpenPeriodStatus = 1;
    private const byte ClosedPeriodStatus = 2;
    private const byte CreditType = 0;
    private const byte DebitType = 1;
    private const int MaximumExcelRows = 50000;
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string PkrNumberFormat =
        "\"PKR \"#,##0.00;[Red](\"PKR \"#,##0.00);\"PKR \"0.00";
    private const string DateNumberFormat = "dd-mmm-yyyy";

    private readonly ApplicationDbContext _dbContext;
    private readonly IAccountingCalculationService _accountingCalculationService;

    public ReportsService(
        ApplicationDbContext dbContext,
        IAccountingCalculationService accountingCalculationService)
    {
        _dbContext = dbContext;
        _accountingCalculationService = accountingCalculationService;
    }

    public Task<ManagementResult<PeriodAccountingSummaryResponse>> GetPeriodSummaryAsync(
        int periodId,
        CancellationToken cancellationToken = default)
    {
        return _accountingCalculationService.GetPeriodSummaryAsync(periodId, cancellationToken);
    }

    public async Task<ManagementResult<PagedResult<MemberFinancialReportRow>>> GetMemberFinancialReportAsync(
        int periodId,
        int? memberId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var pageError = ValidatePage(pageNumber, pageSize);
        if (pageError is not null)
        {
            return Failure<PagedResult<MemberFinancialReportRow>>(ManagementErrorCode.Validation, pageError);
        }

        var filterError = await ValidateFiltersAsync(
            periodId,
            memberId,
            fromDate: null,
            toDate: null,
            periodRequired: true,
            cancellationToken: cancellationToken);

        if (filterError is not null)
        {
            return Failure<PagedResult<MemberFinancialReportRow>>(filterError.Code, filterError.Message);
        }

        var summaryResult = await _accountingCalculationService
            .GetPeriodSummaryAsync(periodId, cancellationToken);

        if (!summaryResult.Succeeded)
        {
            return CopyFailure<PeriodAccountingSummaryResponse, PagedResult<MemberFinancialReportRow>>(summaryResult);
        }

        var rows = summaryResult.Value!.Members
            .Where(member => !memberId.HasValue || member.MemberId == memberId.Value)
            .Select(member => ToMemberFinancialReportRow(summaryResult.Value, member))
            .ToArray();

        if (memberId.HasValue && rows.Length == 0)
        {
            return Failure<PagedResult<MemberFinancialReportRow>>(
                ManagementErrorCode.NotFound,
                "The member is not included in this period's share snapshot.");
        }

        var pageItems = rows
            .Skip(checked((pageNumber - 1) * pageSize))
            .Take(pageSize)
            .ToArray();

        return ManagementResult<PagedResult<MemberFinancialReportRow>>.Success(
            new PagedResult<MemberFinancialReportRow>(pageItems, pageNumber, pageSize, rows.Length));
    }

    public async Task<ManagementResult<MemberFinancialReportRow>> GetMyMemberFinancialReportAsync(
        int periodId,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var result = await _accountingCalculationService.GetMyPeriodAccountingAsync(
            periodId,
            actorUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            return CopyFailure<MemberAccountingResponse, MemberFinancialReportRow>(result);
        }

        var response = result.Value!;
        return ManagementResult<MemberFinancialReportRow>.Success(
            ToMemberFinancialReportRow(
                response.PeriodId,
                response.PeriodName,
                response.Member));
    }

    public async Task<ManagementResult<PagedResult<DailyExpenseReportRow>>> GetDailyExpenseReportAsync(
        int? periodId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var pageError = ValidatePage(pageNumber, pageSize);
        if (pageError is not null)
        {
            return Failure<PagedResult<DailyExpenseReportRow>>(ManagementErrorCode.Validation, pageError);
        }

        var filterError = await ValidateFiltersAsync(
            periodId,
            memberId: null,
            fromDate,
            toDate,
            periodRequired: false,
            cancellationToken: cancellationToken);

        if (filterError is not null)
        {
            return Failure<PagedResult<DailyExpenseReportRow>>(filterError.Code, filterError.Message);
        }

        var query = BuildDailyExpenseQuery(periodId, fromDate, toDate);
        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(row => row.ExpenseDate)
            .ThenBy(row => row.PeriodId)
            .Skip(checked((pageNumber - 1) * pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return ManagementResult<PagedResult<DailyExpenseReportRow>>.Success(
            new PagedResult<DailyExpenseReportRow>(rows, pageNumber, pageSize, totalCount));
    }

    public async Task<ManagementResult<PagedResult<ContributionHistoryReportRow>>> GetContributionHistoryAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var pageError = ValidatePage(pageNumber, pageSize);
        if (pageError is not null)
        {
            return Failure<PagedResult<ContributionHistoryReportRow>>(ManagementErrorCode.Validation, pageError);
        }

        var filterError = await ValidateFiltersAsync(
            periodId,
            memberId,
            fromDate,
            toDate,
            periodRequired: false,
            cancellationToken: cancellationToken);

        if (filterError is not null)
        {
            return Failure<PagedResult<ContributionHistoryReportRow>>(filterError.Code, filterError.Message);
        }

        var query = BuildContributionQuery(periodId, memberId, fromDate, toDate);
        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(row => row.ContributionDate)
            .ThenByDescending(row => row.Id)
            .Skip(checked((pageNumber - 1) * pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return ManagementResult<PagedResult<ContributionHistoryReportRow>>.Success(
            new PagedResult<ContributionHistoryReportRow>(rows, pageNumber, pageSize, totalCount));
    }

    public async Task<ManagementResult<PagedResult<AdjustmentReportRow>>> GetAdjustmentReportAsync(
        int? periodId,
        int? memberId,
        string? type,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var pageError = ValidatePage(pageNumber, pageSize);
        if (pageError is not null)
        {
            return Failure<PagedResult<AdjustmentReportRow>>(ManagementErrorCode.Validation, pageError);
        }

        var filterError = await ValidateFiltersAsync(
            periodId,
            memberId,
            fromDate,
            toDate,
            periodRequired: false,
            cancellationToken: cancellationToken);

        if (filterError is not null)
        {
            return Failure<PagedResult<AdjustmentReportRow>>(filterError.Code, filterError.Message);
        }

        if (type is not null && !TryParseAdjustmentType(type, out _))
        {
            return Failure<PagedResult<AdjustmentReportRow>>(
                ManagementErrorCode.Validation,
                "type must be either Credit or Debit.");
        }

        var query = BuildAdjustmentQuery(periodId, memberId, type, fromDate, toDate);
        var totalCount = await query.CountAsync(cancellationToken);
        var projections = await query
            .OrderByDescending(row => row.AdjustmentDate)
            .ThenByDescending(row => row.Id)
            .Skip(checked((pageNumber - 1) * pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var rows = projections.Select(ToAdjustmentReportRow).ToArray();
        return ManagementResult<PagedResult<AdjustmentReportRow>>.Success(
            new PagedResult<AdjustmentReportRow>(rows, pageNumber, pageSize, totalCount));
    }

    public async Task<ManagementResult<PagedResult<SettlementResponse>>> GetSettlementReportAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var pageError = ValidatePage(pageNumber, pageSize);
        if (pageError is not null)
        {
            return Failure<PagedResult<SettlementResponse>>(ManagementErrorCode.Validation, pageError);
        }

        var filterError = await ValidateFiltersAsync(
            periodId,
            memberId,
            fromDate,
            toDate,
            periodRequired: false,
            cancellationToken: cancellationToken);

        if (filterError is not null)
        {
            return Failure<PagedResult<SettlementResponse>>(filterError.Code, filterError.Message);
        }

        var query = BuildSettlementQuery(periodId, memberId, fromDate, toDate);
        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(row => row.SettlementDate)
            .ThenByDescending(row => row.Id)
            .Skip(checked((pageNumber - 1) * pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return ManagementResult<PagedResult<SettlementResponse>>.Success(
            new PagedResult<SettlementResponse>(rows, pageNumber, pageSize, totalCount));
    }

    public async Task<ManagementResult<OverallGroupFinancialSummaryResponse>> GetGroupFinancialSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        var periods = await _dbContext.AccountingPeriods
            .AsNoTracking()
            .Where(period => period.Status == OpenPeriodStatus || period.Status == ClosedPeriodStatus)
            .OrderByDescending(period => period.StartDate)
            .ThenByDescending(period => period.Id)
            .Select(period => new
            {
                period.Id,
                period.Name,
                period.StartDate,
                period.EndDate
            })
            .ToListAsync(cancellationToken);

        var periodIds = periods.Select(period => period.Id).ToArray();
        var settlementTotals = new Dictionary<int, decimal>();

        if (periodIds.Length > 0)
        {
            var settlementRows = await _dbContext.MemberTransferSettlements
                .AsNoTracking()
                .Where(settlement => periodIds.Contains(settlement.PeriodId))
                .GroupBy(settlement => settlement.PeriodId)
                .Select(group => new
                {
                    PeriodId = group.Key,
                    Total = group.Sum(settlement => settlement.Amount)
                })
                .ToListAsync(cancellationToken);

            settlementTotals = settlementRows.ToDictionary(row => row.PeriodId, row => row.Total);
        }

        var periodSummaries = new List<PeriodGroupSummaryRow>(periods.Count);
        foreach (var period in periods)
        {
            var accountingResult = await _accountingCalculationService
                .GetPeriodSummaryAsync(period.Id, cancellationToken);

            if (!accountingResult.Succeeded)
            {
                return CopyFailure<PeriodAccountingSummaryResponse, OverallGroupFinancialSummaryResponse>(
                    accountingResult);
            }

            var accounting = accountingResult.Value!;
            var totalSettlements = settlementTotals.GetValueOrDefault(period.Id, 0m);

            periodSummaries.Add(new PeriodGroupSummaryRow(
                period.Id,
                period.Name,
                period.StartDate,
                period.EndDate,
                accounting.Status,
                accounting.TotalExpenses,
                accounting.TotalCredits,
                accounting.TotalDebits,
                accounting.TotalCredits + accounting.TotalDebits,
                accounting.NetSharedExpense,
                accounting.TotalContributions,
                totalSettlements,
                accounting.TotalReceivable,
                accounting.TotalPayable));
        }

        var activeMemberCount = await _dbContext.Members
            .AsNoTracking()
            .CountAsync(member => member.IsActive, cancellationToken);

        return ManagementResult<OverallGroupFinancialSummaryResponse>.Success(
            new OverallGroupFinancialSummaryResponse(
                activeMemberCount,
                periodSummaries.Count,
                periodSummaries.Sum(period => period.TotalExpenses),
                periodSummaries.Sum(period => period.TotalCredits),
                periodSummaries.Sum(period => period.TotalDebits),
                periodSummaries.Sum(period => period.TotalAdjustments),
                periodSummaries.Sum(period => period.NetSharedExpense),
                periodSummaries.Sum(period => period.TotalContributions),
                periodSummaries.Sum(period => period.TotalSettlements),
                periodSummaries.Sum(period => period.TotalReceivable),
                periodSummaries.Sum(period => period.TotalPayable),
                periodSummaries));
    }

    public async Task<ManagementResult<ReportFileResponse>> ExportPeriodSummaryAsync(
        int periodId,
        CancellationToken cancellationToken = default)
    {
        var result = await _accountingCalculationService
            .GetPeriodSummaryAsync(periodId, cancellationToken);

        if (!result.Succeeded)
        {
            return CopyFailure<PeriodAccountingSummaryResponse, ReportFileResponse>(result);
        }

        var summary = result.Value!;
        var memberRows = summary.Members
            .Select(member => ToMemberFinancialReportRow(summary, member))
            .ToArray();

        var file = CreateExcelFile(
            $"period-summary-{summary.PeriodId}.xlsx",
            workbook => BuildPeriodSummaryWorkbook(workbook, summary, memberRows));

        return ManagementResult<ReportFileResponse>.Success(file);
    }

    public Task<ManagementResult<ReportFileResponse>> ExportMemberFinancialReportAsync(
        int periodId,
        int? memberId,
        CancellationToken cancellationToken = default)
    {
        return ExportPagedAsync(
            GetMemberFinancialReportAsync(
                periodId,
                memberId,
                pageNumber: 1,
                pageSize: MaximumExcelRows,
                cancellationToken),
            $"member-balances-period-{periodId}.xlsx",
            BuildMemberFinancialWorkbook);
    }

    public async Task<ManagementResult<ReportFileResponse>> ExportMyMemberFinancialReportAsync(
        int periodId,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var result = await GetMyMemberFinancialReportAsync(periodId, actorUserId, cancellationToken);
        if (!result.Succeeded)
        {
            return CopyFailure<MemberFinancialReportRow, ReportFileResponse>(result);
        }

        var file = CreateExcelFile(
            $"my-member-balance-period-{periodId}.xlsx",
            workbook => BuildMemberFinancialWorkbook(
                workbook,
                new[] { result.Value! }));

        return ManagementResult<ReportFileResponse>.Success(file);
    }

    public Task<ManagementResult<ReportFileResponse>> ExportDailyExpenseReportAsync(
        int? periodId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        return ExportPagedAsync(
            GetDailyExpenseReportAsync(
                periodId,
                fromDate,
                toDate,
                pageNumber: 1,
                pageSize: MaximumExcelRows,
                cancellationToken),
            "daily-expense-report.xlsx",
            BuildDailyExpenseWorkbook);
    }

    public Task<ManagementResult<ReportFileResponse>> ExportContributionHistoryAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        return ExportPagedAsync(
            GetContributionHistoryAsync(
                periodId,
                memberId,
                fromDate,
                toDate,
                pageNumber: 1,
                pageSize: MaximumExcelRows,
                cancellationToken),
            "contribution-history.xlsx",
            BuildContributionWorkbook);
    }

    public Task<ManagementResult<ReportFileResponse>> ExportAdjustmentReportAsync(
        int? periodId,
        int? memberId,
        string? type,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        return ExportPagedAsync(
            GetAdjustmentReportAsync(
                periodId,
                memberId,
                type,
                fromDate,
                toDate,
                pageNumber: 1,
                pageSize: MaximumExcelRows,
                cancellationToken),
            "adjustment-report.xlsx",
            BuildAdjustmentWorkbook);
    }

    public Task<ManagementResult<ReportFileResponse>> ExportSettlementReportAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        return ExportPagedAsync(
            GetSettlementReportAsync(
                periodId,
                memberId,
                fromDate,
                toDate,
                pageNumber: 1,
                pageSize: MaximumExcelRows,
                cancellationToken),
            "settlement-report.xlsx",
            BuildSettlementWorkbook);
    }

    public async Task<ManagementResult<ReportFileResponse>> ExportGroupFinancialSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await GetGroupFinancialSummaryAsync(cancellationToken);
        if (!result.Succeeded)
        {
            return CopyFailure<OverallGroupFinancialSummaryResponse, ReportFileResponse>(result);
        }

        var summary = result.Value!;
        var file = CreateExcelFile(
            "group-financial-summary.xlsx",
            workbook => BuildGroupSummaryWorkbook(workbook, summary));

        return ManagementResult<ReportFileResponse>.Success(file);
    }

    private IQueryable<DailyExpenseReportRow> BuildDailyExpenseQuery(
        int? periodId,
        DateOnly? fromDate,
        DateOnly? toDate)
    {
        var query = _dbContext.DailyExpenses.AsNoTracking().AsQueryable();

        if (periodId.HasValue)
        {
            query = query.Where(expense => expense.PeriodId == periodId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(expense => expense.ExpenseDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(expense => expense.ExpenseDate <= toDate.Value);
        }

        return query
            .GroupBy(expense => new
            {
                expense.PeriodId,
                PeriodName = expense.Period.Name,
                expense.ExpenseDate
            })
            .Select(group => new DailyExpenseReportRow(
                group.Key.PeriodId,
                group.Key.PeriodName,
                group.Key.ExpenseDate,
                group.Count(),
                group.Sum(expense => expense.Amount)));
    }

    private IQueryable<ContributionHistoryReportRow> BuildContributionQuery(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate)
    {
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

        return query.Select(contribution => new ContributionHistoryReportRow(
            contribution.Id,
            contribution.PeriodId,
            contribution.Period.Name,
            contribution.MemberId,
            contribution.Member.FullName,
            contribution.ContributionDate,
            contribution.Amount,
            contribution.Remarks,
            contribution.CreatedBy,
            contribution.CreatedAt,
            contribution.UpdatedAt));
    }

    private IQueryable<AdjustmentReportProjection> BuildAdjustmentQuery(
        int? periodId,
        int? memberId,
        string? requestedType,
        DateOnly? fromDate,
        DateOnly? toDate)
    {
        var query = _dbContext.PeriodAdjustments.AsNoTracking().AsQueryable();

        if (periodId.HasValue)
        {
            query = query.Where(adjustment => adjustment.PeriodId == periodId.Value);
        }

        if (memberId.HasValue)
        {
            query = query.Where(adjustment => adjustment.MemberId == memberId.Value);
        }

        if (requestedType is not null &&
            TryParseAdjustmentType(requestedType, out var adjustmentType))
        {
            query = query.Where(adjustment => adjustment.AdjustmentType == adjustmentType);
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

        return query.Select(adjustment => new AdjustmentReportProjection(
            adjustment.Id,
            adjustment.PeriodId,
            adjustment.Period.Name,
            adjustment.MemberId,
            adjustment.Member == null ? null : adjustment.Member.FullName,
            adjustment.AdjustmentDate,
            adjustment.AdjustmentType,
            adjustment.Amount,
            adjustment.Description,
            adjustment.CreatedBy,
            adjustment.CreatedAt));
    }

    private IQueryable<SettlementResponse> BuildSettlementQuery(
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

        return query.Select(settlement => new SettlementResponse(
            settlement.Id,
            settlement.PeriodId,
            settlement.Period.Name,
            settlement.PayerMemberId,
            settlement.PayerMember.FullName,
            settlement.ReceiverMemberId,
            settlement.ReceiverMember.FullName,
            settlement.Amount,
            settlement.SettlementDate,
            settlement.Description,
            settlement.CreatedBy,
            settlement.CreatedAt,
            settlement.UpdatedAt));
    }

    private async Task<FilterError?> ValidateFiltersAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        bool periodRequired,
        CancellationToken cancellationToken)
    {
        if (periodRequired && !periodId.HasValue)
        {
            return new FilterError(ManagementErrorCode.Validation, "periodId is required.");
        }

        if (periodId.HasValue && periodId.Value <= 0)
        {
            return new FilterError(ManagementErrorCode.Validation, "periodId must be positive.");
        }

        if (memberId.HasValue && memberId.Value <= 0)
        {
            return new FilterError(ManagementErrorCode.Validation, "memberId must be positive.");
        }

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            return new FilterError(
                ManagementErrorCode.Validation,
                "fromDate must be earlier than or equal to toDate.");
        }

        if (periodId.HasValue && !await _dbContext.AccountingPeriods.AsNoTracking()
                .AnyAsync(period => period.Id == periodId.Value, cancellationToken))
        {
            return new FilterError(ManagementErrorCode.NotFound, "Accounting period was not found.");
        }

        if (memberId.HasValue && !await _dbContext.Members.AsNoTracking()
                .AnyAsync(member => member.Id == memberId.Value, cancellationToken))
        {
            return new FilterError(ManagementErrorCode.NotFound, "Member was not found.");
        }

        return null;
    }

    private async Task<ManagementResult<ReportFileResponse>> ExportPagedAsync<T>(
        Task<ManagementResult<PagedResult<T>>> resultTask,
        string fileName,
        Action<XLWorkbook, IReadOnlyList<T>> writeWorkbook)
        where T : class
    {
        var result = await resultTask;
        if (!result.Succeeded)
        {
            return CopyFailure<PagedResult<T>, ReportFileResponse>(result);
        }

        var page = result.Value!;
        if (page.TotalCount > page.Items.Count)
        {
            return Failure<ReportFileResponse>(
                ManagementErrorCode.Conflict,
                $"The matching report exceeds the Excel export limit of {MaximumExcelRows:N0} rows. Narrow the filters before exporting.");
        }

        var file = CreateExcelFile(fileName, workbook => writeWorkbook(workbook, page.Items));
        return ManagementResult<ReportFileResponse>.Success(file);
    }

    private static ReportFileResponse CreateExcelFile(
        string fileName,
        Action<XLWorkbook> buildWorkbook)
    {
        using var workbook = new XLWorkbook();
        buildWorkbook(workbook);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return new ReportFileResponse(fileName, ExcelContentType, stream.ToArray());
    }

    private static void BuildPeriodSummaryWorkbook(
        XLWorkbook workbook,
        PeriodAccountingSummaryResponse summary,
        IReadOnlyList<MemberFinancialReportRow> memberRows)
    {
        var sheet = workbook.Worksheets.Add("Period Summary");
        InitializeSheet(sheet, "Period Accounting Summary", new[] { "Metric", "Value" });

        var row = 4;
        WriteTextMetric(sheet, row++, "Period", summary.PeriodName);
        WriteTextMetric(sheet, row++, "Status", summary.Status);
        WriteTextMetric(sheet, row++, "Start Date", summary.StartDate.ToDateTime(TimeOnly.MinValue));
        WriteTextMetric(sheet, row++, "End Date (exclusive)", summary.EndDate.ToDateTime(TimeOnly.MinValue));
        WriteMoneyMetric(sheet, row++, "Total Expenses", summary.TotalExpenses);
        WriteMoneyMetric(sheet, row++, "Total Credits", summary.TotalCredits);
        WriteMoneyMetric(sheet, row++, "Total Debits", summary.TotalDebits);
        WriteMoneyMetric(sheet, row++, "Net Shared Expense", summary.NetSharedExpense);
        WriteTextMetric(sheet, row++, "Total Share Units", summary.TotalShareUnits);
        WriteMoneyMetric(sheet, row++, "Base Share Value", summary.BaseShareValue);
        WriteMoneyMetric(sheet, row++, "Total Contributions", summary.TotalContributions);
        WriteMoneyMetric(sheet, row++, "Total Receivable", summary.TotalReceivable);
        WriteMoneyMetric(sheet, row++, "Total Payable", summary.TotalPayable);
        WriteTextMetric(sheet, row++, "Rounding Method", summary.RoundingMethod);
        ApplySheetLayout(sheet, 3, 2, row - 1);

        BuildMemberFinancialWorkbook(workbook, memberRows);
    }

    private static void BuildMemberFinancialWorkbook(
        XLWorkbook workbook,
        IReadOnlyList<MemberFinancialReportRow> rows)
    {
        var sheet = workbook.Worksheets.Add("Member Balances");
        var headers = new[]
        {
            "Period ID",
            "Period",
            "Member ID",
            "Member",
            "Share Weight",
            "Unrounded Share",
            "Allocated Share",
            "Rounding Adjustment",
            "Contributions",
            "Balance",
            "Receivable",
            "Payable",
            "Balance Meaning"
        };
        InitializeSheet(sheet, "Member-wise Share and Balance", headers);

        var dataStartRow = 4;
        for (var index = 0; index < rows.Count; index++)
        {
            var row = dataStartRow + index;
            var item = rows[index];
            sheet.Cell(row, 1).Value = item.PeriodId;
            sheet.Cell(row, 2).Value = item.PeriodName;
            sheet.Cell(row, 3).Value = item.MemberId;
            sheet.Cell(row, 4).Value = item.MemberName;
            sheet.Cell(row, 5).Value = item.ShareWeight;
            sheet.Cell(row, 6).Value = item.UnroundedShareAmount;
            sheet.Cell(row, 7).Value = item.ShareAmount;
            sheet.Cell(row, 8).Value = item.RoundingAdjustment;
            sheet.Cell(row, 9).Value = item.ContributionTotal;
            sheet.Cell(row, 10).Value = item.Balance;
            sheet.Cell(row, 11).Value = item.Receivable;
            sheet.Cell(row, 12).Value = item.Payable;
            sheet.Cell(row, 13).Value = item.BalanceMeaning;
        }

        var totalRow = dataStartRow + rows.Count;
        sheet.Cell(totalRow, 4).Value = "Totals";
        sheet.Cell(totalRow, 6).Value = rows.Sum(item => item.UnroundedShareAmount);
        sheet.Cell(totalRow, 7).Value = rows.Sum(item => item.ShareAmount);
        sheet.Cell(totalRow, 8).Value = rows.Sum(item => item.RoundingAdjustment);
        sheet.Cell(totalRow, 9).Value = rows.Sum(item => item.ContributionTotal);
        sheet.Cell(totalRow, 10).Value = rows.Sum(item => item.Balance);
        sheet.Cell(totalRow, 11).Value = rows.Sum(item => item.Receivable);
        sheet.Cell(totalRow, 12).Value = rows.Sum(item => item.Payable);
        StyleTotalsRow(sheet, totalRow, headers.Length);
        FormatMoneyColumns(sheet, dataStartRow, totalRow, 6, 7, 8, 9, 10, 11, 12);
        sheet.Range(1, 5, totalRow, 5).Style.NumberFormat.Format = "0.000";
        ApplySheetLayout(sheet, 3, headers.Length, dataStartRow + rows.Count - 1);
    }

    private static void BuildDailyExpenseWorkbook(
        XLWorkbook workbook,
        IReadOnlyList<DailyExpenseReportRow> rows)
    {
        var sheet = workbook.Worksheets.Add("Daily Expenses");
        var headers = new[] { "Period ID", "Period", "Expense Date", "Expense Count", "Daily Total" };
        InitializeSheet(sheet, "Daily Expense Totals", headers);

        var dataStartRow = 4;
        for (var index = 0; index < rows.Count; index++)
        {
            var row = dataStartRow + index;
            var item = rows[index];
            sheet.Cell(row, 1).Value = item.PeriodId;
            sheet.Cell(row, 2).Value = item.PeriodName;
            sheet.Cell(row, 3).Value = item.ExpenseDate.ToDateTime(TimeOnly.MinValue);
            sheet.Cell(row, 4).Value = item.ExpenseCount;
            sheet.Cell(row, 5).Value = item.TotalAmount;
        }

        var totalRow = dataStartRow + rows.Count;
        sheet.Cell(totalRow, 2).Value = "Totals";
        sheet.Cell(totalRow, 4).Value = rows.Sum(item => item.ExpenseCount);
        sheet.Cell(totalRow, 5).Value = rows.Sum(item => item.TotalAmount);
        StyleTotalsRow(sheet, totalRow, headers.Length);
        sheet.Column(3).Style.NumberFormat.Format = DateNumberFormat;
        FormatMoneyColumns(sheet, dataStartRow, totalRow, 5);
        ApplySheetLayout(sheet, 3, headers.Length, dataStartRow + rows.Count - 1);
    }

    private static void BuildContributionWorkbook(
        XLWorkbook workbook,
        IReadOnlyList<ContributionHistoryReportRow> rows)
    {
        var sheet = workbook.Worksheets.Add("Contributions");
        var headers = new[]
        {
            "Contribution ID", "Period ID", "Period", "Member ID", "Member",
            "Contribution Date", "Amount", "Remarks", "Created At"
        };
        InitializeSheet(sheet, "Contribution History", headers);

        var dataStartRow = 4;
        for (var index = 0; index < rows.Count; index++)
        {
            var row = dataStartRow + index;
            var item = rows[index];
            sheet.Cell(row, 1).Value = item.Id;
            sheet.Cell(row, 2).Value = item.PeriodId;
            sheet.Cell(row, 3).Value = item.PeriodName;
            sheet.Cell(row, 4).Value = item.MemberId;
            sheet.Cell(row, 5).Value = item.MemberName;
            sheet.Cell(row, 6).Value = item.ContributionDate.ToDateTime(TimeOnly.MinValue);
            sheet.Cell(row, 7).Value = item.Amount;
            sheet.Cell(row, 8).Value = item.Description ?? string.Empty;
            sheet.Cell(row, 9).Value = item.CreatedAt;
        }

        var totalRow = dataStartRow + rows.Count;
        sheet.Cell(totalRow, 6).Value = "Totals";
        sheet.Cell(totalRow, 7).Value = rows.Sum(item => item.Amount);
        StyleTotalsRow(sheet, totalRow, headers.Length);
        sheet.Column(6).Style.NumberFormat.Format = DateNumberFormat;
        sheet.Column(9).Style.NumberFormat.Format = "dd-mmm-yyyy hh:mm";
        FormatMoneyColumns(sheet, dataStartRow, totalRow, 7);
        ApplySheetLayout(sheet, 3, headers.Length, dataStartRow + rows.Count - 1);
    }

    private static void BuildAdjustmentWorkbook(
        XLWorkbook workbook,
        IReadOnlyList<AdjustmentReportRow> rows)
    {
        var sheet = workbook.Worksheets.Add("Adjustments");
        var headers = new[]
        {
            "Adjustment ID", "Period ID", "Period", "Member ID", "Member",
            "Adjustment Date", "Type", "Amount", "Description", "Created At"
        };
        InitializeSheet(sheet, "Period Adjustments", headers);

        var dataStartRow = 4;
        for (var index = 0; index < rows.Count; index++)
        {
            var row = dataStartRow + index;
            var item = rows[index];
            sheet.Cell(row, 1).Value = item.Id;
            sheet.Cell(row, 2).Value = item.PeriodId;
            sheet.Cell(row, 3).Value = item.PeriodName;
            if (item.MemberId.HasValue)
            {
                sheet.Cell(row, 4).Value = item.MemberId.Value;
            }
            sheet.Cell(row, 5).Value = item.MemberName ?? string.Empty;
            if (item.AdjustmentDate.HasValue)
            {
                sheet.Cell(row, 6).Value = item.AdjustmentDate.Value.ToDateTime(TimeOnly.MinValue);
            }
            sheet.Cell(row, 7).Value = item.Type;
            sheet.Cell(row, 8).Value = item.Amount;
            sheet.Cell(row, 9).Value = item.Reason;
            sheet.Cell(row, 10).Value = item.CreatedAt;
        }

        var totalRow = dataStartRow + rows.Count;
        sheet.Cell(totalRow, 7).Value = "Total";
        sheet.Cell(totalRow, 8).Value = rows.Sum(item => item.Amount);
        StyleTotalsRow(sheet, totalRow, headers.Length);
        sheet.Column(6).Style.NumberFormat.Format = DateNumberFormat;
        sheet.Column(10).Style.NumberFormat.Format = "dd-mmm-yyyy hh:mm";
        FormatMoneyColumns(sheet, dataStartRow, totalRow, 8);
        ApplySheetLayout(sheet, 3, headers.Length, dataStartRow + rows.Count - 1);
    }

    private static void BuildSettlementWorkbook(
        XLWorkbook workbook,
        IReadOnlyList<SettlementResponse> rows)
    {
        var sheet = workbook.Worksheets.Add("Settlements");
        var headers = new[]
        {
            "Settlement ID", "Period ID", "Period", "Settlement Date",
            "Payer Member ID", "Payer", "Receiver Member ID", "Receiver",
            "Amount", "Description", "Created At"
        };
        InitializeSheet(sheet, "Member-to-member Settlements", headers);

        var dataStartRow = 4;
        for (var index = 0; index < rows.Count; index++)
        {
            var row = dataStartRow + index;
            var item = rows[index];
            sheet.Cell(row, 1).Value = item.Id;
            sheet.Cell(row, 2).Value = item.PeriodId;
            sheet.Cell(row, 3).Value = item.PeriodName;
            sheet.Cell(row, 4).Value = item.SettlementDate.ToDateTime(TimeOnly.MinValue);
            sheet.Cell(row, 5).Value = item.PayerMemberId;
            sheet.Cell(row, 6).Value = item.PayerMemberName;
            sheet.Cell(row, 7).Value = item.ReceiverMemberId;
            sheet.Cell(row, 8).Value = item.ReceiverMemberName;
            sheet.Cell(row, 9).Value = item.Amount;
            sheet.Cell(row, 10).Value = item.Description;
            sheet.Cell(row, 11).Value = item.CreatedAt;
        }

        var totalRow = dataStartRow + rows.Count;
        sheet.Cell(totalRow, 8).Value = "Total";
        sheet.Cell(totalRow, 9).Value = rows.Sum(item => item.Amount);
        StyleTotalsRow(sheet, totalRow, headers.Length);
        sheet.Column(4).Style.NumberFormat.Format = DateNumberFormat;
        sheet.Column(11).Style.NumberFormat.Format = "dd-mmm-yyyy hh:mm";
        FormatMoneyColumns(sheet, dataStartRow, totalRow, 9);
        ApplySheetLayout(sheet, 3, headers.Length, dataStartRow + rows.Count - 1);
    }

    private static void BuildGroupSummaryWorkbook(
        XLWorkbook workbook,
        OverallGroupFinancialSummaryResponse summary)
    {
        var summarySheet = workbook.Worksheets.Add("Group Summary");
        InitializeSheet(summarySheet, "Overall Group Financial Summary", new[] { "Metric", "Value" });
        var row = 4;
        WriteTextMetric(summarySheet, row++, "Active Members", summary.ActiveMemberCount);
        WriteTextMetric(summarySheet, row++, "Included Periods", summary.PeriodCount);
        WriteMoneyMetric(summarySheet, row++, "Total Expenses", summary.TotalExpenses);
        WriteMoneyMetric(summarySheet, row++, "Total Credits", summary.TotalCredits);
        WriteMoneyMetric(summarySheet, row++, "Total Debits", summary.TotalDebits);
        WriteMoneyMetric(summarySheet, row++, "Total Adjustments", summary.TotalAdjustments);
        WriteMoneyMetric(summarySheet, row++, "Net Shared Expense", summary.NetSharedExpense);
        WriteMoneyMetric(summarySheet, row++, "Total Contributions", summary.TotalContributions);
        WriteMoneyMetric(summarySheet, row++, "Total Member-to-member Settlements", summary.TotalSettlements);
        WriteMoneyMetric(summarySheet, row++, "Total Receivable", summary.TotalReceivable);
        WriteMoneyMetric(summarySheet, row++, "Total Payable", summary.TotalPayable);
        ApplySheetLayout(summarySheet, 3, 2, row - 1);

        var periodSheet = workbook.Worksheets.Add("Periods");
        var headers = new[]
        {
            "Period ID", "Period", "Start Date", "End Date (exclusive)", "Status",
            "Expenses", "Credits", "Debits", "Adjustments", "Net Shared Expense",
            "Contributions", "Settlements", "Receivable", "Payable"
        };
        InitializeSheet(periodSheet, "Financial Totals by Period", headers);

        var dataStartRow = 4;
        for (var index = 0; index < summary.Periods.Count; index++)
        {
            var currentRow = dataStartRow + index;
            var period = summary.Periods[index];
            periodSheet.Cell(currentRow, 1).Value = period.PeriodId;
            periodSheet.Cell(currentRow, 2).Value = period.PeriodName;
            periodSheet.Cell(currentRow, 3).Value = period.StartDate.ToDateTime(TimeOnly.MinValue);
            periodSheet.Cell(currentRow, 4).Value = period.EndDate.ToDateTime(TimeOnly.MinValue);
            periodSheet.Cell(currentRow, 5).Value = period.Status;
            periodSheet.Cell(currentRow, 6).Value = period.TotalExpenses;
            periodSheet.Cell(currentRow, 7).Value = period.TotalCredits;
            periodSheet.Cell(currentRow, 8).Value = period.TotalDebits;
            periodSheet.Cell(currentRow, 9).Value = period.TotalAdjustments;
            periodSheet.Cell(currentRow, 10).Value = period.NetSharedExpense;
            periodSheet.Cell(currentRow, 11).Value = period.TotalContributions;
            periodSheet.Cell(currentRow, 12).Value = period.TotalSettlements;
            periodSheet.Cell(currentRow, 13).Value = period.TotalReceivable;
            periodSheet.Cell(currentRow, 14).Value = period.TotalPayable;
        }

        var totalRow = dataStartRow + summary.Periods.Count;
        periodSheet.Cell(totalRow, 5).Value = "Totals";
        for (var column = 6; column <= 14; column++)
        {
            periodSheet.Cell(totalRow, column).Value = summary.Periods.Sum(period => column switch
            {
                6 => period.TotalExpenses,
                7 => period.TotalCredits,
                8 => period.TotalDebits,
                9 => period.TotalAdjustments,
                10 => period.NetSharedExpense,
                11 => period.TotalContributions,
                12 => period.TotalSettlements,
                13 => period.TotalReceivable,
                14 => period.TotalPayable,
                _ => 0m
            });
        }

        StyleTotalsRow(periodSheet, totalRow, headers.Length);
        periodSheet.Column(3).Style.NumberFormat.Format = DateNumberFormat;
        periodSheet.Column(4).Style.NumberFormat.Format = DateNumberFormat;
        FormatMoneyColumns(periodSheet, dataStartRow, totalRow, 6, 7, 8, 9, 10, 11, 12, 13, 14);
        ApplySheetLayout(periodSheet, 3, headers.Length, dataStartRow + summary.Periods.Count - 1);
    }

    private static void InitializeSheet(
        IXLWorksheet sheet,
        string title,
        IReadOnlyList<string> headers)
    {
        sheet.Cell(1, 1).Value = title;
        sheet.Range(1, 1, 1, headers.Count).Merge();
        sheet.Row(1).Style.Font.Bold = true;
        sheet.Row(1).Style.Font.FontSize = 16;
        sheet.Row(1).Style.Font.FontColor = XLColor.FromHtml("#17365D");

        for (var index = 0; index < headers.Count; index++)
        {
            sheet.Cell(3, index + 1).Value = headers[index];
        }

        var header = sheet.Range(3, 1, 3, headers.Count);
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
        header.Style.Alignment.WrapText = true;
    }

    private static void ApplySheetLayout(
        IXLWorksheet sheet,
        int headerRow,
        int lastColumn,
        int lastDataRow)
    {
        sheet.SheetView.FreezeRows(headerRow);
        var lastFilterRow = Math.Max(headerRow, lastDataRow);
        sheet.Range(headerRow, 1, lastFilterRow, lastColumn).SetAutoFilter();
        sheet.Columns().AdjustToContents();
        sheet.Row(headerRow).Height = 30;
    }

    private static void StyleTotalsRow(IXLWorksheet sheet, int row, int lastColumn)
    {
        var totals = sheet.Range(row, 1, row, lastColumn);
        totals.Style.Font.Bold = true;
        totals.Style.Fill.BackgroundColor = XLColor.FromHtml("#E2F0D9");
        totals.Style.Border.TopBorder = XLBorderStyleValues.Thin;
    }

    private static void FormatMoneyColumns(
        IXLWorksheet sheet,
        int firstRow,
        int lastRow,
        params int[] columns)
    {
        if (lastRow < firstRow)
        {
            return;
        }

        foreach (var column in columns)
        {
            sheet.Range(firstRow, column, lastRow, column)
                .Style.NumberFormat.Format = PkrNumberFormat;
        }
    }

    private static void WriteTextMetric(IXLWorksheet sheet, int row, string label, string value)
    {
        sheet.Cell(row, 1).Value = label;
        sheet.Cell(row, 2).Value = value;
    }

    private static void WriteTextMetric(IXLWorksheet sheet, int row, string label, int value)
    {
        sheet.Cell(row, 1).Value = label;
        sheet.Cell(row, 2).Value = value;
    }

    private static void WriteTextMetric(IXLWorksheet sheet, int row, string label, decimal value)
    {
        sheet.Cell(row, 1).Value = label;
        sheet.Cell(row, 2).Value = value;
        sheet.Cell(row, 2).Style.NumberFormat.Format = "#,##0.000";
    }

    private static void WriteTextMetric(IXLWorksheet sheet, int row, string label, DateTime value)
    {
        sheet.Cell(row, 1).Value = label;
        sheet.Cell(row, 2).Value = value;
        sheet.Cell(row, 2).Style.NumberFormat.Format = DateNumberFormat;
    }

    private static void WriteMoneyMetric(IXLWorksheet sheet, int row, string label, decimal value)
    {
        sheet.Cell(row, 1).Value = label;
        sheet.Cell(row, 2).Value = value;
        sheet.Cell(row, 2).Style.NumberFormat.Format = PkrNumberFormat;
    }

    private static MemberFinancialReportRow ToMemberFinancialReportRow(
        PeriodAccountingSummaryResponse summary,
        MemberAccountingLineResponse member)
    {
        return ToMemberFinancialReportRow(summary.PeriodId, summary.PeriodName, member);
    }

    private static MemberFinancialReportRow ToMemberFinancialReportRow(
        int periodId,
        string periodName,
        MemberAccountingLineResponse member)
    {
        return new MemberFinancialReportRow(
            periodId,
            periodName,
            member.MemberId,
            member.MemberName,
            member.ShareWeight,
            member.UnroundedShareAmount,
            member.ShareAmount,
            member.RoundingAdjustment,
            member.ContributionTotal,
            member.Balance,
            member.Balance > 0 ? member.Balance : 0m,
            member.Balance < 0 ? -member.Balance : 0m,
            member.BalanceMeaning);
    }

    private static AdjustmentReportRow ToAdjustmentReportRow(AdjustmentReportProjection projection)
    {
        return new AdjustmentReportRow(
            projection.Id,
            projection.PeriodId,
            projection.PeriodName,
            projection.MemberId,
            projection.MemberName,
            projection.AdjustmentDate,
            AdjustmentTypeName(projection.AdjustmentType),
            projection.Amount,
            projection.Reason,
            projection.CreatedBy,
            projection.CreatedAt);
    }

    private static string AdjustmentTypeName(byte type) => type switch
    {
        CreditType => "Credit",
        DebitType => "Debit",
        _ => "Unknown"
    };

    private static bool TryParseAdjustmentType(string? type, out byte adjustmentType)
    {
        if (string.Equals(type?.Trim(), "Credit", StringComparison.OrdinalIgnoreCase))
        {
            adjustmentType = CreditType;
            return true;
        }

        if (string.Equals(type?.Trim(), "Debit", StringComparison.OrdinalIgnoreCase))
        {
            adjustmentType = DebitType;
            return true;
        }

        adjustmentType = 0;
        return type is null;
    }

    private static string? ValidatePage(int pageNumber, int pageSize)
    {
        if (pageNumber < 1 || pageSize < 1 || (long)(pageNumber - 1) * pageSize > int.MaxValue)
        {
            return "pageNumber and pageSize must be positive and the requested offset must fit Int32.";
        }

        return null;
    }

    private static ManagementResult<T> Failure<T>(ManagementErrorCode code, string message)
        where T : class =>
        ManagementResult<T>.Failure(code, message);

    private static ManagementResult<TTarget> CopyFailure<TSource, TTarget>(
        ManagementResult<TSource> result)
        where TSource : class
        where TTarget : class =>
        ManagementResult<TTarget>.Failure(
            result.ErrorCode,
            result.Message ?? "The request could not be completed.");

    private sealed record FilterError(ManagementErrorCode Code, string Message);

    private sealed record AdjustmentReportProjection(
        long Id,
        int PeriodId,
        string PeriodName,
        int? MemberId,
        string? MemberName,
        DateOnly? AdjustmentDate,
        byte AdjustmentType,
        decimal Amount,
        string Reason,
        int? CreatedBy,
        DateTime CreatedAt);
}
