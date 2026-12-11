using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Auth;
internal static class AuthUser
{
    public static CurrentUserDto Dto(User user) => new(user.Id, user.FullName, user.Email, user.AvatarUrl,
        user.UserRoles.Select(x => x.Role.Name).Distinct().Order().ToArray());
    public static bool Eligible(User? user, DateTime utcNow) =>
        user is not null && user.IsActive && !user.IsDeleted && (user.LockoutEnd is null || user.LockoutEnd <= utcNow);
}
