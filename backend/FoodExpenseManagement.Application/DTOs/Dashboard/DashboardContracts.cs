#nullable enable

using System.Collections.Generic;
using FoodExpenseManagement.Application.DTOs.Accounting;
using FoodExpenseManagement.Application.DTOs.Contributions;
using FoodExpenseManagement.Application.DTOs.DailyExpenses;
using FoodExpenseManagement.Application.DTOs.Reports;
using FoodExpenseManagement.Application.DTOs.Settlements;

namespace FoodExpenseManagement.Application.DTOs.Dashboard;

public sealed record AdminDashboardResponse(
    OverallGroupFinancialSummaryResponse GroupStatistics,
    PeriodAccountingSummaryResponse? CurrentOpenPeriodSummary,
    IReadOnlyList<DailyExpenseResponse> RecentExpenses,
    IReadOnlyList<ContributionResponse> RecentContributions,
    IReadOnlyList<SettlementResponse> RecentSettlements,
    IReadOnlyList<PeriodGroupSummaryRow> HistoricalPeriodSummaries);

public sealed record MemberDashboardResponse(
    int MemberId,
    string MemberName,
    MemberAccountingResponse? CurrentOpenPeriodSummary,
    IReadOnlyList<MemberAccountingResponse> HistoricalPeriodSummaries,
    IReadOnlyList<ContributionResponse> RecentContributions,
    IReadOnlyList<SettlementResponse> RecentSettlements);
