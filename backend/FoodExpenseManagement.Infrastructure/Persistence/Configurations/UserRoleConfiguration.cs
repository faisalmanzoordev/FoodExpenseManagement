using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations
{
    public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
    {
        public void Configure(EntityTypeBuilder<UserRole> builder)
        {
            builder.ToTable("UserRoles", "dbo");

            builder.HasKey(x => new { x.UserId, x.RoleId })
                .HasName("PK_UserRoles")
                .IsClustered();

            builder.Property(x => x.UserId).HasColumnType("int");
            builder.Property(x => x.RoleId).HasColumnType("int");

            builder.Property(x => x.AssignedAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("(SYSUTCDATETIME())")
                .IsRequired();

            builder.HasOne(x => x.User)
                .WithMany(x => x.UserRoles)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_UserRoles_Users");

            builder.HasOne(x => x.Role)
                .WithMany(x => x.UserRoles)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_UserRoles_Roles");

            builder.HasIndex(x => new { x.RoleId, x.UserId })
                .HasDatabaseName("IX_UserRoles_RoleId_UserId")
                .IsClustered(false);
        }
    }
}
