using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Domain.Entities
{
    public sealed class User
    {
        public int Id { get; set; }
        public int? MemberId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string PasswordHash { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public Member? Member { get; set; }
        public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
        public ICollection<AccountingPeriod> CreatedAccountingPeriods { get; set; } = new List<AccountingPeriod>();
        public ICollection<AccountingPeriod> ClosedAccountingPeriods { get; set; } = new List<AccountingPeriod>();
        public ICollection<DailyExpense> CreatedDailyExpenses { get; set; } = new List<DailyExpense>();
        public ICollection<Holiday> CreatedHolidays { get; set; } = new List<Holiday>();
        public ICollection<MemberContribution> CreatedMemberContributions { get; set; } = new List<MemberContribution>();
        public ICollection<PeriodAdjustment> CreatedPeriodAdjustments { get; set; } = new List<PeriodAdjustment>();
        public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
    }
}
