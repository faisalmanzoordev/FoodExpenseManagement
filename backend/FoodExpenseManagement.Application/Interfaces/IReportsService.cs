using System;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Accounting;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.DTOs.Reports;
using FoodExpenseManagement.Application.DTOs.Settlements;

namespace FoodExpenseManagement.Application.Interfaces;

public interface IReportsService
{
    Task<ManagementResult<PeriodAccountingSummaryResponse>> GetPeriodSummaryAsync(
        int periodId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<MemberFinancialReportRow>>> GetMemberFinancialReportAsync(
        int periodId,
        int? memberId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<MemberFinancialReportRow>> GetMyMemberFinancialReportAsync(
        int periodId,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<DailyExpenseReportRow>>> GetDailyExpenseReportAsync(
        int? periodId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<ContributionHistoryReportRow>>> GetContributionHistoryAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<AdjustmentReportRow>>> GetAdjustmentReportAsync(
        int? periodId,
        int? memberId,
        string? type,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<SettlementResponse>>> GetSettlementReportAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<OverallGroupFinancialSummaryResponse>> GetGroupFinancialSummaryAsync(
        CancellationToken cancellationToken = default);

    Task<ManagementResult<ReportFileResponse>> ExportPeriodSummaryAsync(
        int periodId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<ReportFileResponse>> ExportMemberFinancialReportAsync(
        int periodId,
        int? memberId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<ReportFileResponse>> ExportMyMemberFinancialReportAsync(
        int periodId,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<ReportFileResponse>> ExportDailyExpenseReportAsync(
        int? periodId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<ReportFileResponse>> ExportContributionHistoryAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<ReportFileResponse>> ExportAdjustmentReportAsync(
        int? periodId,
        int? memberId,
        string? type,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<ReportFileResponse>> ExportSettlementReportAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<ReportFileResponse>> ExportGroupFinancialSummaryAsync(
        CancellationToken cancellationToken = default);
}
