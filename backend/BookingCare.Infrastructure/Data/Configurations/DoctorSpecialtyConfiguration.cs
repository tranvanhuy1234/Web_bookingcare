using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class DoctorSpecialtyConfiguration : IEntityTypeConfiguration<DoctorSpecialty>
{
    public void Configure(EntityTypeBuilder<DoctorSpecialty> builder)
    {
        builder.ToTable("DoctorSpecialties");
        builder.HasKey(x => new { x.DoctorId, x.SpecialtyId });
        builder.Property(x => x.DoctorId).HasColumnType("int").IsRequired();
        builder.Property(x => x.SpecialtyId).HasColumnType("int").IsRequired();
        builder.Property(x => x.IsPrimary).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.IsActive).HasColumnType("bit").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.AssignedAt).HasColumnType("datetime2").IsRequired();
        builder.HasIndex(x => x.DoctorId).HasDatabaseName("IX_DoctorSpecialties_DoctorId").IsUnique().HasFilter("[IsPrimary] = 1 AND [IsActive] = 1");
        builder.HasOne(x => x.Doctor).WithMany(x => x.DoctorSpecialties).HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_DoctorSpecialties_Doctors_DoctorId");
        builder.HasOne(x => x.Specialty).WithMany(x => x.DoctorSpecialties).HasForeignKey(x => x.SpecialtyId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_DoctorSpecialties_Specialties_SpecialtyId");
    }
}
