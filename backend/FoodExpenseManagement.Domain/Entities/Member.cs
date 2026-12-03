using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Domain.Entities
{
    public sealed class Member
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public decimal ShareWeight { get; set; } = 1.000m;
        public DateOnly? JoinedDate { get; set; }
        public DateOnly? LeftDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public ICollection<User> Users { get; set; } = new List<User>();
        public ICollection<MemberContribution> Contributions { get; set; } = new List<MemberContribution>();
        public ICollection<PeriodMemberShare> PeriodMemberShares { get; set; } = new List<PeriodMemberShare>();
        public ICollection<MemberSettlement> Settlements { get; set; } = new List<MemberSettlement>();
    }
}
