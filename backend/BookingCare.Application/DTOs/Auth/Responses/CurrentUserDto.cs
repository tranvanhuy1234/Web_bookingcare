namespace BookingCare.Application.DTOs.Auth.Responses;

public sealed record CurrentUserDto(int Id, string FullName, string Email, string? AvatarUrl, IReadOnlyList<string> Roles);
