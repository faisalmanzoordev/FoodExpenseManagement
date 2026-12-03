using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations
{
    public sealed class MemberConfiguration : IEntityTypeConfiguration<Member>
    {
        public void Configure(EntityTypeBuilder<Member> builder)
        {
            builder.ToTable("Members", "dbo", table =>
            {
                table.HasCheckConstraint(
                    "CK_Members_ActiveDates",
                    "[LeftDate] IS NULL OR [LeftDate] >= [JoinedDate]");

                table.HasCheckConstraint(
                    "CK_Members_ShareWeightPositive",
                    "[ShareWeight] > 0");
            });

            builder.HasKey(x => x.Id).HasName("PK_Members").IsClustered();
            builder.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();

            builder.Property(x => x.FullName)
                .HasColumnType("nvarchar(150)")
                .HasMaxLength(150)
                .IsRequired();

            builder.Property(x => x.IsActive)
                .HasColumnType("bit")
                .HasDefaultValue(true)
                .IsRequired();

            builder.Property(x => x.ShareWeight)
                .HasColumnType("decimal(8,3)")
                .HasPrecision(8, 3)
                .HasDefaultValue(1.000m)
                .IsRequired();

            builder.Property(x => x.JoinedDate).HasColumnType("date");
            builder.Property(x => x.LeftDate).HasColumnType("date");

            builder.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("(SYSUTCDATETIME())")
                .IsRequired();

            builder.Property(x => x.UpdatedAt).HasColumnType("datetime2(7)");

            builder.HasIndex(x => x.FullName)
                .HasDatabaseName("IX_Members_Active_FullName")
                .HasFilter("[IsActive] = 1")
                .IncludeProperties(x => new { x.JoinedDate, x.LeftDate })
                .IsClustered(false);
        }
    }
}
