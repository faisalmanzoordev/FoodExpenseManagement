using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Domain.Entities
{
    public sealed class PeriodAdjustment
    {
        public long Id { get; set; }
        public int PeriodId { get; set; }
        public byte AdjustmentType { get; set; }
        public decimal Amount { get; set; }
        public string Description { get; set; } = string.Empty;
        public int? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }

        public AccountingPeriod Period { get; set; } = null!;
        public User? CreatedByUser { get; set; }
    }
}
