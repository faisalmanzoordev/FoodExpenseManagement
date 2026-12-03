using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Domain.Entities
{
    public sealed class PeriodMemberShare
    {
        public int Id { get; set; }
        public int PeriodId { get; set; }
        public int MemberId { get; set; }
        public decimal ShareWeight { get; set; }
        public DateTime CreatedAt { get; set; }

        public AccountingPeriod Period { get; set; } = null!;
        public Member Member { get; set; } = null!;
    }
}
