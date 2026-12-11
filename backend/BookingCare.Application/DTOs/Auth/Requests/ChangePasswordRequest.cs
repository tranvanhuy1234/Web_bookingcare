namespace BookingCare.Application.DTOs.Auth.Requests;

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword, string ConfirmPassword);
