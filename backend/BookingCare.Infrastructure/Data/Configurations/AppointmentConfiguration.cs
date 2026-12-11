using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments", table =>
        {
            table.HasCheckConstraint("CK_Appointments_Status", "[Status] BETWEEN 0 AND 6");
            table.HasCheckConstraint("CK_Appointments_ConsultationFee", "[ConsultationFee] >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("int").IsRequired();
        builder.Property(x => x.AppointmentCode).HasMaxLength(30).IsUnicode().IsRequired();
        builder.Property(x => x.PatientId).HasColumnType("int").IsRequired();
        builder.Property(x => x.DoctorId).HasColumnType("int").IsRequired();
        builder.Property(x => x.SpecialtyId).HasColumnType("int").IsRequired();
        builder.Property(x => x.TimeSlotId).HasColumnType("int").IsRequired();
        builder.Property(x => x.Status).HasColumnType("int").HasConversion<int>().HasDefaultValue((AppointmentStatus)0).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsUnicode().IsRequired(false);
        builder.Property(x => x.ConsultationFee).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.CancellationReason).HasMaxLength(500).IsUnicode().IsRequired(false);
        builder.Property(x => x.RescheduledFromId).HasColumnType("int").IsRequired(false);
        builder.Property(x => x.ConfirmedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.CancelledAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.CompletedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => x.AppointmentCode).HasDatabaseName("IX_Appointments_AppointmentCode").IsUnique();
        builder.HasIndex(x => x.TimeSlotId).HasDatabaseName("IX_Appointments_TimeSlotId").IsUnique().HasFilter("[Status] IN (0, 1, 2, 5)");
        builder.HasIndex(x => x.RescheduledFromId).HasDatabaseName("IX_Appointments_RescheduledFromId").IsUnique().HasFilter("[RescheduledFromId] IS NOT NULL");
        builder.HasIndex(x => new { x.PatientId, x.Status }).HasDatabaseName("IX_Appointments_PatientId_Status");
        builder.HasIndex(x => new { x.DoctorId, x.Status }).HasDatabaseName("IX_Appointments_DoctorId_Status");
        builder.HasOne(x => x.Patient).WithMany(x => x.Appointments).HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Appointments_Patients_PatientId");
        builder.HasOne(x => x.Doctor).WithMany(x => x.Appointments).HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Appointments_Doctors_DoctorId");
        builder.HasOne(x => x.Specialty).WithMany(x => x.Appointments).HasForeignKey(x => x.SpecialtyId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Appointments_Specialties_SpecialtyId");
        builder.HasOne(x => x.DoctorSpecialty).WithMany(x => x.Appointments).HasForeignKey(x => new { x.DoctorId, x.SpecialtyId }).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Appointments_DoctorSpecialties_DoctorId_SpecialtyId");
        builder.HasOne(x => x.TimeSlot).WithMany(x => x.Appointments).HasForeignKey(x => x.TimeSlotId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Appointments_TimeSlots_TimeSlotId");
        builder.HasOne(x => x.RescheduledFrom).WithOne(x => x.ReplacementAppointment).HasForeignKey<Appointment>(x => x.RescheduledFromId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Appointments_Appointments_RescheduledFromId");
    }
}
