namespace BookingCare.Application.DTOs.Auth.Responses;

// Nội bộ Application → API, tuyệt đối không serialize toàn bộ kết quả này.
public sealed record TokenResult(AuthResponse Response, string RefreshToken, DateTime RefreshExpiresAt);
