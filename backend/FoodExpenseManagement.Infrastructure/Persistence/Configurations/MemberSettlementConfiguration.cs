using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations
{
    public sealed class MemberSettlementConfiguration : IEntityTypeConfiguration<MemberSettlement>
    {
        public void Configure(EntityTypeBuilder<MemberSettlement> builder)
        {
            builder.ToTable("MemberSettlements", "dbo");

            builder.HasKey(x => x.Id)
                .HasName("PK_MemberSettlements")
                .IsClustered();

            builder.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
            builder.Property(x => x.PeriodId).HasColumnType("int");
            builder.Property(x => x.MemberId).HasColumnType("int");

            builder.Property(x => x.ShareWeight)
                .HasColumnType("decimal(8,3)")
                .HasPrecision(8, 3)
                .IsRequired();

            builder.Property(x => x.ShareAmount)
                .HasColumnType("decimal(18,2)")
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.ContributionTotal)
                .HasColumnType("decimal(18,2)")
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.Balance)
                .HasColumnType("decimal(18,2)")
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.CalculatedAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("(SYSUTCDATETIME())")
                .IsRequired();

            builder.HasAlternateKey(x => new { x.PeriodId, x.MemberId })
                .HasName("UQ_MemberSettlements_PeriodMember")
                .IsClustered(false);

            builder.HasOne(x => x.Period)
                .WithMany(x => x.MemberSettlements)
                .HasForeignKey(x => x.PeriodId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_MemberSettlements_Period");

            builder.HasOne(x => x.Member)
                .WithMany(x => x.Settlements)
                .HasForeignKey(x => x.MemberId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_MemberSettlements_Member");

            builder.HasIndex(x => new { x.MemberId, x.PeriodId })
                .HasDatabaseName("IX_MemberSettlements_Member_Period")
                .IncludeProperties(x => new
                {
                    x.ShareWeight,
                    x.ShareAmount,
                    x.ContributionTotal,
                    x.Balance,
                    x.CalculatedAt
                })
                .IsClustered(false);
        }
    }
}
