#nullable enable

using System;

namespace FoodExpenseManagement.Application.DTOs.Settlements;

public sealed class CreateSettlementRequest
{
    public int? PeriodId { get; init; }
    public int? PayerMemberId { get; init; }
    public int? ReceiverMemberId { get; init; }
    public DateOnly? SettlementDate { get; init; }
    public decimal? Amount { get; init; }
    public string? Description { get; init; }
}

public sealed class UpdateSettlementRequest
{
    public int? PeriodId { get; init; }
    public int? PayerMemberId { get; init; }
    public int? ReceiverMemberId { get; init; }
    public DateOnly? SettlementDate { get; init; }
    public decimal? Amount { get; init; }
    public string? Description { get; init; }
}

public sealed record SettlementResponse(
    long Id,
    int PeriodId,
    string PeriodName,
    int PayerMemberId,
    string PayerMemberName,
    int ReceiverMemberId,
    string ReceiverMemberName,
    decimal Amount,
    DateOnly SettlementDate,
    string Description,
    int? CreatedBy,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
