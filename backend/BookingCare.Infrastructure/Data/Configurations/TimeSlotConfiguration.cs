using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class TimeSlotConfiguration : IEntityTypeConfiguration<TimeSlot>
{
    public void Configure(EntityTypeBuilder<TimeSlot> builder)
    {
        builder.ToTable("TimeSlots", table =>
        {
            table.HasCheckConstraint("CK_TimeSlots_TimeRange", "[EndTime] > [StartTime]");
            table.HasCheckConstraint("CK_TimeSlots_Duration", "DATEDIFF(SECOND, [StartTime], [EndTime]) = 1800");
            table.HasCheckConstraint("CK_TimeSlots_StartAlignment", "DATEPART(MINUTE, [StartTime]) IN (0, 30) AND DATEPART(SECOND, [StartTime]) = 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("int").IsRequired();
        builder.Property(x => x.DoctorScheduleId).HasColumnType("int").IsRequired();
        builder.Property(x => x.StartTime).HasColumnType("time(0)").IsRequired();
        builder.Property(x => x.EndTime).HasColumnType("time(0)").IsRequired();
        builder.Property(x => x.IsBlocked).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.BlockReason).HasMaxLength(255).IsUnicode().IsRequired(false);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => new { x.DoctorScheduleId, x.StartTime }).HasDatabaseName("IX_TimeSlots_DoctorScheduleId_StartTime").IsUnique();
        builder.HasOne(x => x.DoctorSchedule).WithMany(x => x.TimeSlots).HasForeignKey(x => x.DoctorScheduleId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_TimeSlots_DoctorSchedules_DoctorScheduleId");
    }
}
