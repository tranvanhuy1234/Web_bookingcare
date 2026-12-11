namespace BookingCare.Application.DTOs.Auth.Requests;

public sealed record LoginRequest(string Email, string Password);
