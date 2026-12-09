#nullable enable

using System;
using System.Collections.Generic;

namespace FoodExpenseManagement.Application.DTOs.Accounting;

public sealed record MemberAccountingLineResponse(
    int MemberId,
    string MemberName,
    decimal ShareWeight,
    decimal UnroundedShareAmount,
    decimal ShareAmount,
    decimal RoundingAdjustment,
    decimal ContributionTotal,
    decimal Balance,
    string BalanceMeaning);

public sealed record PeriodAdjustmentCalculationDetailResponse(
    long Id,
    int? MemberId,
    string? MemberName,
    DateOnly? AdjustmentDate,
    string Type,
    decimal Amount,
    string Reason);

public sealed record PeriodAccountingSummaryResponse(
    int PeriodId,
    string PeriodName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    decimal TotalExpenses,
    decimal TotalCredits,
    decimal TotalDebits,
    decimal NetSharedExpense,
    decimal TotalShareUnits,
    decimal BaseShareValue,
    decimal TotalContributions,
    decimal TotalReceivable,
    decimal TotalPayable,
    string RoundingMethod,
    IReadOnlyList<PeriodAdjustmentCalculationDetailResponse> Adjustments,
    IReadOnlyList<MemberAccountingLineResponse> Members);

public sealed record MemberAccountingResponse(
    int PeriodId,
    string PeriodName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    MemberAccountingLineResponse Member,
    string CalculationExplanation);
