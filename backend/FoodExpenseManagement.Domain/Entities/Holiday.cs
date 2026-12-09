using System;

namespace FoodExpenseManagement.Domain.Entities;

public sealed class Holiday
{
    public int Id { get; set; }
    public int PeriodId { get; set; }
    public DateOnly HolidayDate { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    public AccountingPeriod Period { get; set; } = null!;
    public User? CreatedByUser { get; set; }
}
