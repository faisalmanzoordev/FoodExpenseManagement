using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations
{
    public sealed class PeriodMemberShareConfiguration : IEntityTypeConfiguration<PeriodMemberShare>
    {
        public void Configure(EntityTypeBuilder<PeriodMemberShare> builder)
        {
            builder.ToTable("PeriodMemberShares", "dbo", table =>
            {
                table.HasCheckConstraint(
                    "CK_PeriodMemberShares_ShareWeightPositive",
                    "[ShareWeight] > 0");
            });

            builder.HasKey(x => x.Id)
                .HasName("PK_PeriodMemberShares")
                .IsClustered();

            builder.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();
            builder.Property(x => x.PeriodId).HasColumnType("int");
            builder.Property(x => x.MemberId).HasColumnType("int");

            builder.Property(x => x.ShareWeight)
                .HasColumnType("decimal(8,3)")
                .HasPrecision(8, 3)
                .HasDefaultValue(1.000m)
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("(SYSUTCDATETIME())")
                .IsRequired();

            builder.HasAlternateKey(x => new { x.PeriodId, x.MemberId })
                .HasName("UQ_PeriodMemberShares_PeriodMember")
                .IsClustered(false);

            builder.HasOne(x => x.Period)
                .WithMany(x => x.PeriodMemberShares)
                .HasForeignKey(x => x.PeriodId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PeriodMemberShares_Period");

            builder.HasOne(x => x.Member)
                .WithMany(x => x.PeriodMemberShares)
                .HasForeignKey(x => x.MemberId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_PeriodMemberShares_Member");

            builder.HasIndex(x => new { x.MemberId, x.PeriodId })
                .HasDatabaseName("IX_PeriodMemberShares_Member_Period")
                .IncludeProperties(x => x.ShareWeight)
                .IsClustered(false);
        }
    }
}
