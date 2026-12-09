#nullable enable

using System;

namespace FoodExpenseManagement.Application.DTOs.PeriodAdjustments;

public sealed class CreatePeriodAdjustmentRequest
{
    public int? PeriodId { get; init; }
    public int? MemberId { get; init; }
    public DateOnly? AdjustmentDate { get; init; }
    public string? Type { get; init; }
    public decimal? Amount { get; init; }
    public string? Reason { get; init; }
}

public sealed class UpdatePeriodAdjustmentRequest
{
    public int? PeriodId { get; init; }
    public int? MemberId { get; init; }
    public DateOnly? AdjustmentDate { get; init; }
    public string? Type { get; init; }
    public decimal? Amount { get; init; }
    public string? Reason { get; init; }
}

public sealed record PeriodAdjustmentResponse(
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
