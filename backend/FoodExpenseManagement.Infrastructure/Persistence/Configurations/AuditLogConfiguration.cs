using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations
{
    public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            builder.ToTable("AuditLogs", "dbo");

            builder.HasKey(x => x.Id).HasName("PK_AuditLogs").IsClustered();
            builder.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();

            builder.Property(x => x.UserId).HasColumnType("int");

            builder.Property(x => x.EntityName)
                .HasColumnType("nvarchar(100)")
                .HasMaxLength(100)
                .IsRequired();

            builder.Property(x => x.EntityId)
                .HasColumnType("nvarchar(100)")
                .HasMaxLength(100)
                .IsRequired();

            builder.Property(x => x.Action)
                .HasColumnName("Action")
                .HasColumnType("nvarchar(50)")
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(x => x.OldValues).HasColumnType("nvarchar(max)");
            builder.Property(x => x.NewValues).HasColumnType("nvarchar(max)");

            builder.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("(SYSUTCDATETIME())")
                .IsRequired();

            builder.HasOne(x => x.User)
                .WithMany(x => x.AuditLogs)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_AuditLogs_Users");

            builder.HasIndex(x => new { x.EntityName, x.EntityId, x.CreatedAt })
                .HasDatabaseName("IX_AuditLogs_Entity_EntityId_CreatedAt")
                .IsDescending(false, false, true)
                .IncludeProperties(x => new { x.Action, x.UserId })
                .IsClustered(false);

            builder.HasIndex(x => x.CreatedAt)
                .HasDatabaseName("IX_AuditLogs_CreatedAt")
                .IsDescending()
                .IsClustered(false);
        }
    }
}
