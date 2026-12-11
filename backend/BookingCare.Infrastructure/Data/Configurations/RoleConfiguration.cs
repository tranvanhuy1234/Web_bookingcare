using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("int").IsRequired();
        builder.Property(x => x.Name).HasMaxLength(50).IsUnicode().IsRequired();
        builder.Property(x => x.Description).HasMaxLength(255).IsUnicode().IsRequired(false);
        builder.HasIndex(x => x.Name).HasDatabaseName("IX_Roles_Name").IsUnique();
        BookingCare.Infrastructure.Data.Seed.RoleSeed.Configure(builder);
    }
}
