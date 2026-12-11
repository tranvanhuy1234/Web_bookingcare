namespace BookingCare.Application.DTOs.Auth.Responses;

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, CurrentUserDto User);
