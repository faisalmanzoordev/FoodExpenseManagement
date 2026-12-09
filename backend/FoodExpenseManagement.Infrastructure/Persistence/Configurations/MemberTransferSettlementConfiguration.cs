using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations;

public sealed class MemberTransferSettlementConfiguration
    : IEntityTypeConfiguration<MemberTransferSettlement>
{
    public void Configure(EntityTypeBuilder<MemberTransferSettlement> builder)
    {
        builder.ToTable("MemberTransferSettlements", "dbo", table =>
        {
            table.HasCheckConstraint(
                "CK_MemberTransferSettlements_AmountPositive",
                "[Amount] > 0");

            table.HasCheckConstraint(
                "CK_MemberTransferSettlements_PayerReceiverDifferent",
                "[PayerMemberId] <> [ReceiverMemberId]");
        });

        builder.HasKey(entity => entity.Id)
            .HasName("PK_MemberTransferSettlements")
            .IsClustered();

        builder.Property(entity => entity.Id)
            .HasColumnType("bigint")
            .UseIdentityColumn();

        builder.Property(entity => entity.PeriodId)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(entity => entity.PayerMemberId)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(entity => entity.ReceiverMemberId)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(entity => entity.SettlementDate)
            .HasColumnType("date")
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

        builder.Property(entity => entity.UpdatedAt)
            .HasColumnType("datetime2(7)");

        builder.HasOne(entity => entity.Period)
            .WithMany()
            .HasForeignKey(entity => entity.PeriodId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_MemberTransferSettlements_Period");

        builder.HasOne(entity => entity.PayerMember)
            .WithMany()
            .HasForeignKey(entity => entity.PayerMemberId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_MemberTransferSettlements_PayerMember");

        builder.HasOne(entity => entity.ReceiverMember)
            .WithMany()
            .HasForeignKey(entity => entity.ReceiverMemberId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_MemberTransferSettlements_ReceiverMember");

        builder.HasOne(entity => entity.CreatedByUser)
            .WithMany()
            .HasForeignKey(entity => entity.CreatedBy)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_MemberTransferSettlements_CreatedBy");

        builder.HasIndex(entity => new
            {
                entity.PeriodId,
                entity.SettlementDate,
                entity.Id
            })
            .HasDatabaseName("IX_MemberTransferSettlements_Period_Date")
            .IsDescending(false, true, true)
            .IncludeProperties(entity => new
            {
                entity.PayerMemberId,
                entity.ReceiverMemberId,
                entity.Amount
            })
            .IsClustered(false);

        builder.HasIndex(entity => new
            {
                entity.PayerMemberId,
                entity.SettlementDate
            })
            .HasDatabaseName("IX_MemberTransferSettlements_Payer_Date")
            .IsDescending(false, true)
            .IncludeProperties(entity => new
            {
                entity.PeriodId,
                entity.ReceiverMemberId,
                entity.Amount
            })
            .IsClustered(false);

        builder.HasIndex(entity => new
            {
                entity.ReceiverMemberId,
                entity.SettlementDate
            })
            .HasDatabaseName("IX_MemberTransferSettlements_Receiver_Date")
            .IsDescending(false, true)
            .IncludeProperties(entity => new
            {
                entity.PeriodId,
                entity.PayerMemberId,
                entity.Amount
            })
            .IsClustered(false);
    }
}
