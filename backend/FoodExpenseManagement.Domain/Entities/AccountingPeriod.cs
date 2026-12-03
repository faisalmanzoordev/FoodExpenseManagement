using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Domain.Entities
{
    public sealed class AccountingPeriod
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public byte Status { get; set; }
        public decimal TotalShareUnits { get; set; }
        public int? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? ClosedBy { get; set; }
        public DateTime? ClosedAt { get; set; }

        public User? CreatedByUser { get; set; }
        public User? ClosedByUser { get; set; }
        public ICollection<DailyExpense> DailyExpenses { get; set; } = new List<DailyExpense>();
        public ICollection<Holiday> Holidays { get; set; } = new List<Holiday>();
        public ICollection<MemberContribution> MemberContributions { get; set; } = new List<MemberContribution>();
        public ICollection<PeriodMemberShare> PeriodMemberShares { get; set; } = new List<PeriodMemberShare>();
        public ICollection<PeriodAdjustment> PeriodAdjustments { get; set; } = new List<PeriodAdjustment>();
        public ICollection<MemberSettlement> MemberSettlements { get; set; } = new List<MemberSettlement>();
    }
}
