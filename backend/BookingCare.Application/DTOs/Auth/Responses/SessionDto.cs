namespace BookingCare.Application.DTOs.Auth.Responses;

public sealed record SessionDto(Guid SessionId, string? DeviceInfo, DateTime CreatedAt, DateTime ExpiresAt, bool IsCurrent);
