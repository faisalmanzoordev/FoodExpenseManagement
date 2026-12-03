#nullable enable

using System;
using System.Collections.Generic;

namespace FoodExpenseManagement.Application.DTOs.AccountingPeriods;

public sealed class CreateAccountingPeriodRequest
{
    public string? Name { get; init; }
    public DateOnly? StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
}

public sealed class UpdateAccountingPeriodRequest
{
    public string? Name { get; init; }
    public DateOnly? StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
}

public sealed record AccountingPeriodSummaryResponse(
    int Id,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    decimal TotalShareUnits,
    int SnapshotMemberCount,
    int? CreatedBy,
    DateTime CreatedAt,
    int? ClosedBy,
    DateTime? ClosedAt);

public sealed record PeriodMemberShareSnapshotResponse(
    int MemberId,
    decimal ShareWeight,
    DateTime CreatedAt);

public sealed record AccountingPeriodDetailResponse(
    int Id,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    decimal TotalShareUnits,
    int? CreatedBy,
    DateTime CreatedAt,
    int? ClosedBy,
    DateTime? ClosedAt,
    IReadOnlyList<PeriodMemberShareSnapshotResponse> MemberShares);
