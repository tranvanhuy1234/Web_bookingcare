using BookingCare.Application.DTOs.Users;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Mappings;
public static class UserMappings
{
    public static UserProfileDto Profile(User u) => new(u.Id,u.FullName,u.Email,u.PhoneNumber,u.AvatarUrl,u.IsEmailVerified,u.UserRoles.Select(r=>r.Role.Name).ToArray(),u.CreatedAt,u.UpdatedAt);
    public static void Apply(User u, UpdateProfileRequest request)
    { u.FullName = request.FullName.Trim(); u.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(); }
}

