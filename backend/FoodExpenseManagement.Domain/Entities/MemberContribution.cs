using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Domain.Entities
{
    public sealed class MemberContribution
    {
        public long Id { get; set; }
        public int PeriodId { get; set; }
        public int MemberId { get; set; }
        public DateOnly ContributionDate { get; set; }
        public decimal Amount { get; set; }
        public string? Remarks { get; set; }
        public int? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public AccountingPeriod Period { get; set; } = null!;
        public Member Member { get; set; } = null!;
        public User? CreatedByUser { get; set; }
    }
}
