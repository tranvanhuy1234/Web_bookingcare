using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class DoctorScheduleConfiguration : IEntityTypeConfiguration<DoctorSchedule>
{
    public void Configure(EntityTypeBuilder<DoctorSchedule> builder)
    {
        builder.ToTable("DoctorSchedules");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("int").IsRequired();
        builder.Property(x => x.DoctorId).HasColumnType("int").IsRequired();
        builder.Property(x => x.WorkDate).HasColumnType("date").IsRequired();
        builder.Property(x => x.IsActive).HasColumnType("bit").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(500).IsUnicode().IsRequired(false);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => new { x.DoctorId, x.WorkDate }).HasDatabaseName("IX_DoctorSchedules_DoctorId_WorkDate").IsUnique();
        builder.HasOne(x => x.Doctor).WithMany(x => x.DoctorSchedules).HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_DoctorSchedules_Doctors_DoctorId");
    }
}
