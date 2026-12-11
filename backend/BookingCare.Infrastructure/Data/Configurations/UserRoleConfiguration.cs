using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRoles");
        builder.HasKey(x => new { x.UserId, x.RoleId });
        builder.Property(x => x.UserId).HasColumnType("int").IsRequired();
        builder.Property(x => x.RoleId).HasColumnType("int").IsRequired();
        builder.Property(x => x.AssignedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.AssignedByUserId).HasColumnType("int").IsRequired(false);
        builder.HasOne(x => x.User).WithMany(x => x.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_UserRoles_Users_UserId");
        builder.HasOne(x => x.Role).WithMany(x => x.UserRoles).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_UserRoles_Roles_RoleId");
        builder.HasOne(x => x.AssignedByUser).WithMany(x => x.AssignedUserRoles).HasForeignKey(x => x.AssignedByUserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_UserRoles_Users_AssignedByUserId");
    }
}
