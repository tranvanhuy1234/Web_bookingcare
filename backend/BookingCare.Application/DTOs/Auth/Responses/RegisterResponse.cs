namespace BookingCare.Application.DTOs.Auth.Responses;

public sealed record RegisterResponse(int UserId, string Email, bool IsEmailVerified, bool VerificationEmailSent)
{
    public string Message => "Đăng ký tài khoản thành công. Bạn có thể đăng nhập ngay.";
}
