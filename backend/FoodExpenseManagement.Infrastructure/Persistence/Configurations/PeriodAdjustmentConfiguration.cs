using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations;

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

        builder.HasKey(entity => entity.Id)
            .HasName("PK_PeriodAdjustments")
            .IsClustered();

        builder.Property(entity => entity.Id)
            .HasColumnType("bigint")
            .UseIdentityColumn();

        builder.Property(entity => entity.PeriodId)
            .HasColumnType("int")
            .IsRequired();

        // Nullable only to load older rows whose member and date are not recorded.
        // New endpoint-created adjustments always require both fields.
        builder.Property(entity => entity.MemberId)
            .HasColumnType("int");

        builder.Property(entity => entity.AdjustmentDate)
            .HasColumnType("date");

        builder.Property(entity => entity.AdjustmentType)
            .HasColumnType("tinyint")
            .IsRequired();

        builder.Property(entity => entity.Amount)
            .HasColumnType("decimal(18,2)")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(entity => entity.Description)
            .HasColumnType("nvarchar(300)")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(entity => entity.CreatedBy)
            .HasColumnType("int");

        builder.Property(entity => entity.CreatedAt)
            .HasColumnType("datetime2(7)")
            .HasDefaultValueSql("(SYSUTCDATETIME())")
            .IsRequired();

        builder.HasOne(entity => entity.Period)
            .WithMany(period => period.PeriodAdjustments)
            .HasForeignKey(entity => entity.PeriodId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PeriodAdjustments_Period");

        builder.HasOne(entity => entity.Member)
            .WithMany()
            .HasForeignKey(entity => entity.MemberId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PeriodAdjustments_Member");

        builder.HasOne(entity => entity.CreatedByUser)
            .WithMany(user => user.CreatedPeriodAdjustments)
            .HasForeignKey(entity => entity.CreatedBy)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PeriodAdjustments_CreatedBy");

        builder.HasIndex(entity => new { entity.PeriodId, entity.AdjustmentType })
            .HasDatabaseName("IX_PeriodAdjustments_Period_Type")
            .IncludeProperties(entity => entity.Amount)
            .IsClustered(false);

        builder.HasIndex(entity => new
            {
                entity.PeriodId,
                entity.MemberId,
                entity.AdjustmentDate
            })
            .HasDatabaseName("IX_PeriodAdjustments_Period_Member_Date")
            .IncludeProperties(entity => new
            {
                entity.AdjustmentType,
                entity.Amount
            })
            .IsClustered(false);
    }
}
