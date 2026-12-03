using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations
{
    public sealed class AccountingPeriodConfiguration : IEntityTypeConfiguration<AccountingPeriod>
    {
        public void Configure(EntityTypeBuilder<AccountingPeriod> builder)
        {
            builder.ToTable("AccountingPeriods", "dbo", table =>
            {
                table.HasCheckConstraint(
                    "CK_AccountingPeriods_DateOrder",
                    "[StartDate] < [EndDate]");

                table.HasCheckConstraint(
                    "CK_AccountingPeriods_StatusRange",
                    "[Status] IN (0, 1, 2)");

                table.HasCheckConstraint(
                    "CK_AccountingPeriods_TotalShareUnits_NonNegative",
                    "[TotalShareUnits] >= 0");
            });

            builder.HasKey(x => x.Id)
                .HasName("PK_AccountingPeriods")
                .IsClustered();

            builder.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();

            builder.Property(x => x.Name)
                .HasColumnType("nvarchar(150)")
                .HasMaxLength(150)
                .IsRequired();

            builder.Property(x => x.StartDate).HasColumnType("date").IsRequired();
            builder.Property(x => x.EndDate).HasColumnType("date").IsRequired();

            builder.Property(x => x.Status)
                .HasColumnType("tinyint")
                .HasDefaultValue((byte)0)
                .IsRequired();

            builder.Property(x => x.TotalShareUnits)
                .HasColumnType("decimal(12,3)")
                .HasPrecision(12, 3)
                .HasDefaultValue(0.000m)
                .IsRequired();

            builder.Property(x => x.CreatedBy).HasColumnType("int");

            builder.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("(SYSUTCDATETIME())")
                .IsRequired();

            builder.Property(x => x.ClosedBy).HasColumnType("int");
            builder.Property(x => x.ClosedAt).HasColumnType("datetime2(7)");

            builder.HasIndex(x => x.Name)
                .IsUnique()
                .HasDatabaseName("UQ_AccountingPeriods_Name")
                .IsClustered(false);

            builder.HasOne(x => x.CreatedByUser)
                .WithMany(x => x.CreatedAccountingPeriods)
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_AccountingPeriods_CreatedBy");

            builder.HasOne(x => x.ClosedByUser)
                .WithMany(x => x.ClosedAccountingPeriods)
                .HasForeignKey(x => x.ClosedBy)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_AccountingPeriods_ClosedBy");

            builder.HasIndex(x => new { x.Status, x.StartDate })
                .HasDatabaseName("IX_AccountingPeriods_Status_StartDate")
                .IsDescending(false, true)
                .IncludeProperties(x => new { x.EndDate, x.Name, x.ClosedAt })
                .IsClustered(false);
        }
    }
}
