using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations;

public sealed class HolidayConfiguration : IEntityTypeConfiguration<Holiday>
{
    public void Configure(EntityTypeBuilder<Holiday> builder)
    {
        builder.ToTable("Holidays", "dbo");

        builder.HasKey(entity => entity.Id)
            .HasName("PK_Holidays")
            .IsClustered();

        builder.Property(entity => entity.Id)
            .HasColumnType("int")
            .UseIdentityColumn();

        builder.Property(entity => entity.PeriodId)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(entity => entity.HolidayDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(entity => entity.Title)
            .HasColumnType("nvarchar(250)")
            .HasMaxLength(250)
            .HasDefaultValue("Holiday")
            .IsRequired();

        builder.Property(entity => entity.Description)
            .HasColumnType("nvarchar(250)")
            .HasMaxLength(250);

        builder.Property(entity => entity.CreatedBy)
            .HasColumnType("int");

        builder.Property(entity => entity.CreatedAt)
            .HasColumnType("datetime2(7)")
            .HasDefaultValueSql("(SYSUTCDATETIME())")
            .IsRequired();

        // A unique index preserves date uniqueness without treating business fields
        // as an EF primary/alternate key, so those fields remain updateable.
        builder.HasIndex(entity => new { entity.PeriodId, entity.HolidayDate })
            .IsUnique()
            .HasDatabaseName("UQ_Holidays_PeriodDate")
            .IsClustered(false);

        builder.HasOne(entity => entity.Period)
            .WithMany(period => period.Holidays)
            .HasForeignKey(entity => entity.PeriodId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Holidays_Period");

        builder.HasOne(entity => entity.CreatedByUser)
            .WithMany(user => user.CreatedHolidays)
            .HasForeignKey(entity => entity.CreatedBy)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Holidays_CreatedBy");
    }
}
