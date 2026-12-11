using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class SpecialtyConfiguration : IEntityTypeConfiguration<Specialty>
{
    public void Configure(EntityTypeBuilder<Specialty> builder)
    {
        builder.ToTable("Specialties");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("int").IsRequired();
        builder.Property(x => x.Name).HasMaxLength(100).IsUnicode().IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(150).IsUnicode().IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000).IsUnicode().IsRequired(false);
        builder.Property(x => x.ImageUrl).HasMaxLength(500).IsUnicode().IsRequired(false);
        builder.Property(x => x.IsActive).HasColumnType("bit").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.IsDeleted).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.DeletedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnType("datetime2").IsRequired(false);
        builder.HasIndex(x => x.Name).HasDatabaseName("IX_Specialties_Name").IsUnique();
        builder.HasIndex(x => x.Slug).HasDatabaseName("IX_Specialties_Slug").IsUnique();
    }
}
