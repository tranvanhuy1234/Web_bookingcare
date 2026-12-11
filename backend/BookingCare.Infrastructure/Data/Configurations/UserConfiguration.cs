using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", table =>
        {
            table.HasCheckConstraint("CK_Users_FailedLoginAttempts", "[FailedLoginAttempts] >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("int").IsRequired();
        builder.Property(x => x.FullName).HasMaxLength(100).IsUnicode().IsRequired();
        builder.Property(x => x.Email).HasMaxLength(255).IsUnicode().IsRequired();
        builder.Property(x => x.NormalizedEmail).HasMaxLength(255).IsUnicode().IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(512).IsUnicode().IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(20).IsUnicode().IsRequired(false);
        builder.Property(x => x.AvatarUrl).HasMaxLength(500).IsUnicode().IsRequired(false);
        builder.Property(x => x.IsActive).HasColumnType("bit").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.IsEmailVerified).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.FailedLoginAttempts).HasColumnType("int").HasDefaultValue(0).IsRequired();
        builder.Property(x => x.LockoutEnd).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.LastLoginAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.IsDeleted).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.DeletedAt).HasColumnType("datetime2").IsRequired(false);
        builder.HasIndex(x => x.NormalizedEmail).HasDatabaseName("IX_Users_NormalizedEmail").IsUnique();
    }
}
