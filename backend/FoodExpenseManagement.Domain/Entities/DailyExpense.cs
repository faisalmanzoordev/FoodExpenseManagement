using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Domain.Entities
{
    public sealed class DailyExpense
    {
        public long Id { get; set; }
        public int PeriodId { get; set; }
        public DateOnly ExpenseDate { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public int? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public AccountingPeriod Period { get; set; } = null!;
        public User? CreatedByUser { get; set; }
    }
}
