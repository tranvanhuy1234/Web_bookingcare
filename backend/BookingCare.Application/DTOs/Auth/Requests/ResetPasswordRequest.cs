namespace BookingCare.Application.DTOs.Auth.Requests;

public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword, string ConfirmPassword);
