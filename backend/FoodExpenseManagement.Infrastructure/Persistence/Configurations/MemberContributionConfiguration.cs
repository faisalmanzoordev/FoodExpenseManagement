using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations
{
    public sealed class MemberContributionConfiguration : IEntityTypeConfiguration<MemberContribution>
    {
        public void Configure(EntityTypeBuilder<MemberContribution> builder)
        {
            builder.ToTable("MemberContributions", "dbo", table =>
            {
                table.HasCheckConstraint(
                    "CK_MemberContributions_AmountPositive",
                    "[Amount] > 0");
            });

            builder.HasKey(x => x.Id)
                .HasName("PK_MemberContributions")
                .IsClustered();

            builder.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
            builder.Property(x => x.PeriodId).HasColumnType("int");
            builder.Property(x => x.MemberId).HasColumnType("int");
            builder.Property(x => x.ContributionDate).HasColumnType("date").IsRequired();

            builder.Property(x => x.Amount)
                .HasColumnType("decimal(18,2)")
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.Remarks)
                .HasColumnType("nvarchar(250)")
                .HasMaxLength(250);

            builder.Property(x => x.CreatedBy).HasColumnType("int");

            builder.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("(SYSUTCDATETIME())")
                .IsRequired();

            builder.Property(x => x.UpdatedAt).HasColumnType("datetime2(7)");

            builder.HasOne(x => x.Period)
                .WithMany(x => x.MemberContributions)
                .HasForeignKey(x => x.PeriodId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_MemberContributions_Period");

            builder.HasOne(x => x.Member)
                .WithMany(x => x.Contributions)
                .HasForeignKey(x => x.MemberId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_MemberContributions_Member");

            builder.HasOne(x => x.CreatedByUser)
                .WithMany(x => x.CreatedMemberContributions)
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_MemberContributions_CreatedBy");

            builder.HasIndex(x => new { x.PeriodId, x.MemberId, x.ContributionDate })
                .HasDatabaseName("IX_MemberContributions_Period_Member_Date")
                .IncludeProperties(x => x.Amount)
                .IsClustered(false);

            builder.HasIndex(x => new { x.MemberId, x.ContributionDate })
                .HasDatabaseName("IX_MemberContributions_Member_Date")
                .IsDescending(false, true)
                .IncludeProperties(x => new { x.PeriodId, x.Amount })
                .IsClustered(false);
        }
    }
}
