using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications", table =>
        {
            table.HasCheckConstraint("CK_Notifications_Type", "[Type] BETWEEN 0 AND 9");
            table.HasCheckConstraint("CK_Notifications_EmailStatus", "[EmailStatus] BETWEEN 0 AND 3");
            table.HasCheckConstraint("CK_Notifications_RetryCount", "[RetryCount] >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("bigint").IsRequired();
        builder.Property(x => x.UserId).HasColumnType("int").IsRequired();
        builder.Property(x => x.Type).HasColumnType("int").HasConversion<int>().IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsUnicode().IsRequired();
        builder.Property(x => x.Content).HasMaxLength(1000).IsUnicode().IsRequired();
        builder.Property(x => x.AppointmentId).HasColumnType("int").IsRequired(false);
        builder.Property(x => x.ReferenceType).HasMaxLength(50).IsUnicode().IsRequired(false);
        builder.Property(x => x.ReferenceId).HasMaxLength(100).IsUnicode().IsRequired(false);
        builder.Property(x => x.IsRead).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.ReadAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.ScheduledAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.PublishedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.EmailStatus).HasColumnType("int").HasConversion<int>().IsRequired();
        builder.Property(x => x.EmailSentAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.RetryCount).HasColumnType("int").HasDefaultValue(0).IsRequired();
        builder.Property(x => x.DeduplicationKey).HasMaxLength(200).IsUnicode().IsRequired(false);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt }).HasDatabaseName("IX_Notifications_UserId_IsRead_CreatedAt");
        builder.HasIndex(x => x.DeduplicationKey).HasDatabaseName("IX_Notifications_DeduplicationKey").IsUnique().HasFilter("[DeduplicationKey] IS NOT NULL");
        builder.HasOne(x => x.User).WithMany(x => x.Notifications).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Notifications_Users_UserId");
        builder.HasOne(x => x.Appointment).WithMany(x => x.Notifications).HasForeignKey(x => x.AppointmentId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Notifications_Appointments_AppointmentId");
    }
}
