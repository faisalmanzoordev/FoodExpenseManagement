#nullable enable

using System;

namespace FoodExpenseManagement.Application.DTOs.Holidays;

public sealed class CreateHolidayRequest
{
    public int? PeriodId { get; init; }
    public DateOnly? HolidayDate { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
}

public sealed class UpdateHolidayRequest
{
    public int? PeriodId { get; init; }
    public DateOnly? HolidayDate { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
}

public sealed record HolidayResponse(
    int Id,
    int PeriodId,
    string PeriodName,
    DateOnly HolidayDate,
    string Title,
    string? Description,
    int? CreatedBy,
    DateTime CreatedAt);

public sealed record HolidayDeletedResponse(int Id);
