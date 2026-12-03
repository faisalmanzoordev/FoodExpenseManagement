using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations
{
    public sealed class PeriodAdjustmentConfiguration : IEntityTypeConfiguration<PeriodAdjustment>
    {
        public void Configure(EntityTypeBuilder<PeriodAdjustment> builder)
        {
            builder.ToTable("PeriodAdjustments", "dbo", table =>
            {
                table.HasCheckConstraint(
                    "CK_PeriodAdjustments_Type",
                    "[AdjustmentType] IN (0, 1)");

                table.HasCheckConstraint(
                    "CK_PeriodAdjustments_AmountPositive",
                    "[Amount] > 0");
            });

            builder.HasKey(x => x.Id)
                .HasName("PK_PeriodAdjustments")
                .IsClustered();

            builder.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
            builder.Property(x => x.PeriodId).HasColumnType("int");

            builder.Property(x => x.AdjustmentType)
                .HasColumnType("tinyint")
                .IsRequired();

            builder.Property(x => x.Amount)
                .HasColumnType("decimal(18,2)")
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.Description)
                .HasColumnType("nvarchar(300)")
                .HasMaxLength(300)
                .IsRequired();

            builder.Property(x => x.CreatedBy).HasColumnType("int");

            builder.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("(SYSUTCDATETIME())")
                .IsRequired();

            builder.HasOne(x => x.Period)
                .WithMany(x => x.PeriodAdjustments)
                .HasForeignKey(x => x.PeriodId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PeriodAdjustments_Period");

            builder.HasOne(x => x.CreatedByUser)
                .WithMany(x => x.CreatedPeriodAdjustments)
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PeriodAdjustments_CreatedBy");

            builder.HasIndex(x => new { x.PeriodId, x.AdjustmentType })
                .HasDatabaseName("IX_PeriodAdjustments_Period_Type")
                .IncludeProperties(x => x.Amount)
                .IsClustered(false);
        }
    }
}
