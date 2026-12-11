using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.ToTable("PasswordResetTokens", table =>
        {
            table.HasCheckConstraint("CK_PasswordResetTokens_Expiration", "[ExpiresAt] > [CreatedAt]");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("bigint").IsRequired();
        builder.Property(x => x.UserId).HasColumnType("int").IsRequired();
        builder.Property(x => x.TokenHash).HasMaxLength(128).IsUnicode().IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.ExpiresAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.UsedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.RevokedAt).HasColumnType("datetime2").IsRequired(false);
        builder.HasIndex(x => x.TokenHash).HasDatabaseName("IX_PasswordResetTokens_TokenHash").IsUnique();
        builder.HasOne(x => x.User).WithMany(x => x.PasswordResetTokens).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_PasswordResetTokens_Users_UserId");
    }
}
