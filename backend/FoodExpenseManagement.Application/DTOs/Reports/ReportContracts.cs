#nullable enable

using System;
using System.Collections.Generic;

namespace FoodExpenseManagement.Application.DTOs.Reports;

public sealed record MemberFinancialReportRow(
    int PeriodId,
    string PeriodName,
    int MemberId,
    string MemberName,
    decimal ShareWeight,
    decimal UnroundedShareAmount,
    decimal ShareAmount,
    decimal RoundingAdjustment,
    decimal ContributionTotal,
    decimal Balance,
    decimal Receivable,
    decimal Payable,
    string BalanceMeaning);

public sealed record DailyExpenseReportRow(
    int PeriodId,
    string PeriodName,
    DateOnly ExpenseDate,
    int ExpenseCount,
    decimal TotalAmount);

public sealed record ContributionHistoryReportRow(
    long Id,
    int PeriodId,
    string PeriodName,
    int MemberId,
    string MemberName,
    DateOnly ContributionDate,
    decimal Amount,
    string? Description,
    int? CreatedBy,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record AdjustmentReportRow(
    long Id,
    int PeriodId,
    string PeriodName,
    int? MemberId,
    string? MemberName,
    DateOnly? AdjustmentDate,
    string Type,
    decimal Amount,
    string Reason,
    int? CreatedBy,
    DateTime CreatedAt);

public sealed record PeriodGroupSummaryRow(
    int PeriodId,
    string PeriodName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    decimal TotalExpenses,
    decimal TotalCredits,
    decimal TotalDebits,
    decimal TotalAdjustments,
    decimal NetSharedExpense,
    decimal TotalContributions,
    decimal TotalSettlements,
    decimal TotalReceivable,
    decimal TotalPayable);

public sealed record OverallGroupFinancialSummaryResponse(
    int ActiveMemberCount,
    int PeriodCount,
    decimal TotalExpenses,
    decimal TotalCredits,
    decimal TotalDebits,
    decimal TotalAdjustments,
    decimal NetSharedExpense,
    decimal TotalContributions,
    decimal TotalSettlements,
    decimal TotalReceivable,
    decimal TotalPayable,
    IReadOnlyList<PeriodGroupSummaryRow> Periods);

public sealed record ReportFileResponse(
    string FileName,
    string ContentType,
    byte[] Content);
