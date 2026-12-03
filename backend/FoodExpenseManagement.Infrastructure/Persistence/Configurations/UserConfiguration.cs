using FoodExpenseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Persistence.Configurations
{
    public sealed class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("Users", "dbo");

            builder.HasKey(x => x.Id).HasName("PK_Users").IsClustered();
            builder.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();

            builder.Property(x => x.MemberId).HasColumnType("int");

            builder.Property(x => x.UserName)
                .HasColumnType("nvarchar(100)")
                .HasMaxLength(100)
                .IsRequired();

            builder.Property(x => x.Email)
                .HasColumnType("nvarchar(150)")
                .HasMaxLength(150);

            builder.Property(x => x.PasswordHash)
                .HasColumnType("nvarchar(500)")
                .HasMaxLength(500)
                .IsRequired();

            builder.Property(x => x.IsActive)
                .HasColumnType("bit")
                .HasDefaultValue(true)
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("(SYSUTCDATETIME())")
                .IsRequired();

            builder.Property(x => x.UpdatedAt).HasColumnType("datetime2(7)");

            builder.HasIndex(x => x.UserName)
                .IsUnique()
                .HasDatabaseName("UQ_Users_Username")
                .IsClustered(false);

            builder.HasIndex(x => x.Email)
                .IsUnique()
                .HasDatabaseName("UX_Users_Email_NotNull")
                .HasFilter("[Email] IS NOT NULL")
                .IsClustered(false);

            builder.HasIndex(x => x.MemberId)
                .HasDatabaseName("IX_Users_MemberId")
                .IsClustered(false);

            builder.HasOne(x => x.Member)
                .WithMany(x => x.Users)
                .HasForeignKey(x => x.MemberId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Users_Members");
        }
    }
}
