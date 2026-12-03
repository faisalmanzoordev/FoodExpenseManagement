using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence
{
    public sealed class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Role> Roles => Set<Role>();
        public DbSet<Member> Members => Set<Member>();
        public DbSet<User> Users => Set<User>();
        public DbSet<UserRole> UserRoles => Set<UserRole>();
        public DbSet<AccountingPeriod> AccountingPeriods => Set<AccountingPeriod>();
        public DbSet<DailyExpense> DailyExpenses => Set<DailyExpense>();
        public DbSet<Holiday> Holidays => Set<Holiday>();
        public DbSet<MemberContribution> MemberContributions => Set<MemberContribution>();
        public DbSet<PeriodMemberShare> PeriodMemberShares => Set<PeriodMemberShare>();
        public DbSet<PeriodAdjustment> PeriodAdjustments => Set<PeriodAdjustment>();
        public DbSet<MemberSettlement> MemberSettlements => Set<MemberSettlement>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        }
    }
}
