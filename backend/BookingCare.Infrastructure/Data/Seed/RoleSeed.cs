using BookingCare.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Seed;

internal static class RoleSeed
{
    public static void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasData(
            new Role { Id = 1, Name = "Admin", Description = "Quản trị viên" },
            new Role { Id = 2, Name = "Doctor", Description = "Bác sĩ" },
            new Role { Id = 3, Name = "Patient", Description = "Bệnh nhân" });
    }
}
