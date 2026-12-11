using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("Patients", table =>
        {
            table.HasCheckConstraint("CK_Patients_Gender", "[Gender] IS NULL OR [Gender] BETWEEN 0 AND 2");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("int").IsRequired();
        builder.Property(x => x.UserId).HasColumnType("int").IsRequired();
        builder.Property(x => x.DateOfBirth).HasColumnType("date").IsRequired(false);
        builder.Property(x => x.Gender).HasColumnType("int").HasConversion<int>().IsRequired(false);
        builder.Property(x => x.Address).HasMaxLength(500).IsUnicode().IsRequired(false);
        builder.Property(x => x.EmergencyContactName).HasMaxLength(100).IsUnicode().IsRequired(false);
        builder.Property(x => x.EmergencyContactPhone).HasMaxLength(20).IsUnicode().IsRequired(false);
        builder.Property(x => x.IsActive).HasColumnType("bit").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnType("datetime2").IsRequired(false);
        builder.HasIndex(x => x.UserId).HasDatabaseName("IX_Patients_UserId").IsUnique();
        builder.HasOne(x => x.User).WithOne(x => x.Patient).HasForeignKey<Patient>(x => x.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Patients_Users_UserId");
    }
}
