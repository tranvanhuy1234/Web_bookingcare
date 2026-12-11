namespace BookingCare.Application.DTOs.Auth.Requests;

public sealed record RegisterRequest(string FullName, string Email, string? PhoneNumber, string Password, string ConfirmPassword);
