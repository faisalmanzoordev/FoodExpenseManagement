using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations
{
    public sealed class HolidayConfiguration : IEntityTypeConfiguration<Holiday>
    {
        public void Configure(EntityTypeBuilder<Holiday> builder)
        {
            builder.ToTable("Holidays", "dbo");

            builder.HasKey(x => x.Id).HasName("PK_Holidays").IsClustered();
            builder.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();

            builder.Property(x => x.PeriodId).HasColumnType("int");
            builder.Property(x => x.HolidayDate).HasColumnType("date").IsRequired();

            builder.Property(x => x.Description)
                .HasColumnType("nvarchar(250)")
                .HasMaxLength(250);

            builder.Property(x => x.CreatedBy).HasColumnType("int");

            builder.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("(SYSUTCDATETIME())")
                .IsRequired();

            builder.HasAlternateKey(x => new { x.PeriodId, x.HolidayDate })
                .HasName("UQ_Holidays_PeriodDate")
                .IsClustered(false);

            builder.HasOne(x => x.Period)
                .WithMany(x => x.Holidays)
                .HasForeignKey(x => x.PeriodId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Holidays_Period");

            builder.HasOne(x => x.CreatedByUser)
                .WithMany(x => x.CreatedHolidays)
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Holidays_CreatedBy");
        }
    }
}
