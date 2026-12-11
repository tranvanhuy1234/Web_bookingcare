using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors", table =>
        {
            table.HasCheckConstraint("CK_Doctors_ExperienceYears", "[ExperienceYears] >= 0");
            table.HasCheckConstraint("CK_Doctors_ConsultationFee", "[ConsultationFee] >= 0");
            table.HasCheckConstraint("CK_Doctors_Gender", "[Gender] IS NULL OR [Gender] BETWEEN 0 AND 2");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("int").IsRequired();
        builder.Property(x => x.UserId).HasColumnType("int").IsRequired();
        builder.Property(x => x.LicenseNumber).HasMaxLength(100).IsUnicode().IsRequired(false);
        builder.Property(x => x.Qualification).HasMaxLength(100).IsUnicode().IsRequired(false);
        builder.Property(x => x.ExperienceYears).HasColumnType("int").HasDefaultValue(0).IsRequired();
        builder.Property(x => x.Biography).HasColumnType("nvarchar(max)").IsRequired(false);
        builder.Property(x => x.ConsultationFee).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Gender).HasColumnType("int").HasConversion<int>().IsRequired(false);
        builder.Property(x => x.DateOfBirth).HasColumnType("date").IsRequired(false);
        builder.Property(x => x.IsActive).HasColumnType("bit").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.IsDeleted).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.DeletedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnType("datetime2").IsRequired(false);
        builder.HasIndex(x => x.UserId).HasDatabaseName("IX_Doctors_UserId").IsUnique();
        builder.HasIndex(x => x.LicenseNumber).HasDatabaseName("IX_Doctors_LicenseNumber").IsUnique().HasFilter("[LicenseNumber] IS NOT NULL");
        builder.HasOne(x => x.User).WithOne(x => x.Doctor).HasForeignKey<Doctor>(x => x.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Doctors_Users_UserId");
    }
}
