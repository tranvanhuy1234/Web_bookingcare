using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs", table =>
        {
            table.HasCheckConstraint("CK_AuditLogs_OldValuesJson", "[OldValues] IS NULL OR ISJSON([OldValues]) = 1");
            table.HasCheckConstraint("CK_AuditLogs_NewValuesJson", "[NewValues] IS NULL OR ISJSON([NewValues]) = 1");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("bigint").IsRequired();
        builder.Property(x => x.UserId).HasColumnType("int").IsRequired(false);
        builder.Property(x => x.Action).HasMaxLength(100).IsUnicode().IsRequired();
        builder.Property(x => x.EntityName).HasMaxLength(100).IsUnicode().IsRequired(false);
        builder.Property(x => x.EntityId).HasMaxLength(100).IsUnicode().IsRequired(false);
        builder.Property(x => x.OldValues).HasColumnType("nvarchar(max)").IsRequired(false);
        builder.Property(x => x.NewValues).HasColumnType("nvarchar(max)").IsRequired(false);
        builder.Property(x => x.IpAddress).HasMaxLength(45).IsUnicode().IsRequired(false);
        builder.Property(x => x.UserAgent).HasMaxLength(500).IsUnicode().IsRequired(false);
        builder.Property(x => x.RequestPath).HasMaxLength(500).IsUnicode().IsRequired(false);
        builder.Property(x => x.HttpMethod).HasMaxLength(10).IsUnicode().IsRequired(false);
        builder.Property(x => x.StatusCode).HasColumnType("int").IsRequired(false);
        builder.Property(x => x.IsSuccess).HasColumnType("bit").IsRequired();
        builder.Property(x => x.CorrelationId).HasMaxLength(100).IsUnicode().IsRequired(false);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.HasIndex(x => new { x.UserId, x.CreatedAt }).HasDatabaseName("IX_AuditLogs_UserId_CreatedAt");
        builder.HasIndex(x => new { x.EntityName, x.EntityId }).HasDatabaseName("IX_AuditLogs_EntityName_EntityId");
        builder.HasOne(x => x.User).WithMany(x => x.AuditLogs).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_AuditLogs_Users_UserId");
    }
}
