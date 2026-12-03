using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations
{
    public sealed class DailyExpenseConfiguration : IEntityTypeConfiguration<DailyExpense>
    {
        public void Configure(EntityTypeBuilder<DailyExpense> builder)
        {
            builder.ToTable("DailyExpenses", "dbo", table =>
            {
                table.HasCheckConstraint(
                    "CK_DailyExpenses_AmountPositive",
                    "[Amount] > 0");
            });

            builder.HasKey(x => x.Id).HasName("PK_DailyExpenses").IsClustered();
            builder.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();

            builder.Property(x => x.PeriodId).HasColumnType("int");
            builder.Property(x => x.ExpenseDate).HasColumnType("date").IsRequired();

            builder.Property(x => x.Description)
                .HasColumnType("nvarchar(250)")
                .HasMaxLength(250)
                .IsRequired();

            builder.Property(x => x.Amount)
                .HasColumnType("decimal(18,2)")
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.CreatedBy).HasColumnType("int");

            builder.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("(SYSUTCDATETIME())")
                .IsRequired();

            builder.Property(x => x.UpdatedAt).HasColumnType("datetime2(7)");

            builder.HasOne(x => x.Period)
                .WithMany(x => x.DailyExpenses)
                .HasForeignKey(x => x.PeriodId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_DailyExpenses_Period");

            builder.HasOne(x => x.CreatedByUser)
                .WithMany(x => x.CreatedDailyExpenses)
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_DailyExpenses_CreatedBy");

            builder.HasIndex(x => new { x.PeriodId, x.ExpenseDate })
                .HasDatabaseName("IX_DailyExpenses_Period_ExpenseDate")
                .IncludeProperties(x => x.Amount)
                .IsClustered(false);
        }
    }
}
