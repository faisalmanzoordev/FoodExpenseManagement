using System;

namespace FoodExpenseManagement.Domain.Entities;

public sealed class PeriodAdjustment
{
    public long Id { get; set; }
    public int PeriodId { get; set; }

    // Nullable for pre-Phase-5 legacy adjustments; API writes require both values.
    public int? MemberId { get; set; }
    public DateOnly? AdjustmentDate { get; set; }

    // 0 = Credit; 1 = Debit.
    public byte AdjustmentType { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    public AccountingPeriod Period { get; set; } = null!;
    public Member? Member { get; set; }
    public User? CreatedByUser { get; set; }
}
