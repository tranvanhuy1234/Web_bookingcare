using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens", table =>
        {
            table.HasCheckConstraint("CK_RefreshTokens_Expiration", "[ExpiresAt] > [CreatedAt]");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("bigint").IsRequired();
        builder.Property(x => x.UserId).HasColumnType("int").IsRequired();
        builder.Property(x => x.TokenHash).HasMaxLength(128).IsUnicode().IsRequired();
        builder.Property(x => x.ExpiresAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.RevokedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.ReplacedByTokenId).HasColumnType("bigint").IsRequired(false);
        builder.Property(x => x.TokenFamilyId).HasColumnType("uniqueidentifier").IsRequired();
        builder.Property(x => x.IpAddress).HasMaxLength(45).IsUnicode().IsRequired(false);
        builder.Property(x => x.UserAgent).HasMaxLength(500).IsUnicode().IsRequired(false);
        builder.HasIndex(x => x.TokenHash).HasDatabaseName("IX_RefreshTokens_TokenHash").IsUnique();
        builder.HasIndex(x => new { x.UserId, x.ExpiresAt }).HasDatabaseName("IX_RefreshTokens_UserId_ExpiresAt");
        builder.HasOne(x => x.User).WithMany(x => x.RefreshTokens).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_RefreshTokens_Users_UserId");
        builder.HasOne(x => x.ReplacedByToken).WithMany(x => x.ReplacedTokens).HasForeignKey(x => x.ReplacedByTokenId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_RefreshTokens_RefreshTokens_ReplacedByTokenId");
    }
}
