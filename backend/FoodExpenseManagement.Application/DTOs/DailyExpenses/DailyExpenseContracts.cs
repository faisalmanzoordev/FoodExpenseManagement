#nullable enable

using System;

namespace FoodExpenseManagement.Application.DTOs.DailyExpenses;

public sealed class CreateDailyExpenseRequest
{
    public int? PeriodId { get; init; }
    public DateOnly? ExpenseDate { get; init; }
    public string? Description { get; init; }
    public decimal? Amount { get; init; }
}

public sealed class UpdateDailyExpenseRequest
{
    public DateOnly? ExpenseDate { get; init; }
    public string? Description { get; init; }
    public decimal? Amount { get; init; }
}

public sealed record DailyExpenseResponse(
    long Id,
    int PeriodId,
    string PeriodName,
    DateOnly ExpenseDate,
    string Description,
    decimal Amount,
    int? CreatedBy,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
