using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class AppointmentStatusHistoryConfiguration : IEntityTypeConfiguration<AppointmentStatusHistory>
{
    public void Configure(EntityTypeBuilder<AppointmentStatusHistory> builder)
    {
        builder.ToTable("AppointmentStatusHistories", table =>
        {
            table.HasCheckConstraint("CK_AppointmentStatusHistories_OldStatus", "[OldStatus] IS NULL OR [OldStatus] BETWEEN 0 AND 6");
            table.HasCheckConstraint("CK_AppointmentStatusHistories_NewStatus", "[NewStatus] BETWEEN 0 AND 6");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("bigint").IsRequired();
        builder.Property(x => x.AppointmentId).HasColumnType("int").IsRequired();
        builder.Property(x => x.OldStatus).HasColumnType("int").HasConversion<int>().IsRequired(false);
        builder.Property(x => x.NewStatus).HasColumnType("int").HasConversion<int>().IsRequired();
        builder.Property(x => x.ChangedByUserId).HasColumnType("int").IsRequired(false);
        builder.Property(x => x.ChangedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.Note).HasMaxLength(1000).IsUnicode().IsRequired(false);
        builder.HasIndex(x => new { x.AppointmentId, x.ChangedAt }).HasDatabaseName("IX_AppointmentStatusHistories_AppointmentId_ChangedAt");
        builder.HasOne(x => x.Appointment).WithMany(x => x.StatusHistories).HasForeignKey(x => x.AppointmentId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_AppointmentStatusHistories_Appointments_AppointmentId");
        builder.HasOne(x => x.ChangedByUser).WithMany(x => x.AppointmentStatusChanges).HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_AppointmentStatusHistories_Users_ChangedByUserId");
    }
}
