using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Domain.Entities
{
    public sealed class MemberSettlement
    {
        public long Id { get; set; }
        public int PeriodId { get; set; }
        public int MemberId { get; set; }
        public decimal ShareWeight { get; set; }
        public decimal ShareAmount { get; set; }
        public decimal ContributionTotal { get; set; }
        public decimal Balance { get; set; }
        public DateTime CalculatedAt { get; set; }

        public AccountingPeriod Period { get; set; } = null!;
        public Member Member { get; set; } = null!;
    }
}
