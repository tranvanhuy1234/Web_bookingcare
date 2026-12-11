using System.Net.Mail;
using System.Text;
using BookingCare.Application.Common;
using BookingCare.Application.Exceptions;

namespace BookingCare.Application.Validators.Auth;

public static class AuthValidation
{
    private static readonly HashSet<string> CommonPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "passwordpassword", "password123456789", "123456789012345", "1234567890123456",
        "12345678901234567890", "qwertyuiopasdfgh", "qwertyuiopasdfghjkl", "iloveyouiloveyou",
        "letmeinletmeinletmein", "adminadminadminadmin", "bookingcare123456", "thisisapassword",
        "thisismypassword", "correcthorsebatterystaple", "passwordpasswordpassword",
        "abcdefghijklmnop", "111111111111111", "000000000000000", "123456789123456789"
    };
    public static string NormalizeEmail(string email) => email.Trim().Normalize(NormalizationForm.FormKC).ToUpperInvariant();
    public static void Email(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Trim().Length > 255 ||
            !MailAddress.TryCreate(email.Trim(), out var parsed) || parsed.Address != email.Trim() ||
            NormalizeEmail(email).Length > 255)
            throw new ValidationException("Email không hợp lệ.");
    }
    public static void Password(string? password, string? confirmation, AuthSettings settings)
    {
        if (password is null || password.Length < settings.MinimumPasswordLength || password.Length > settings.MaximumPasswordLength)
            throw new ValidationException($"Mật khẩu phải từ {settings.MinimumPasswordLength} đến {settings.MaximumPasswordLength} ký tự.");
        if (password != confirmation) throw new ValidationException("Xác nhận mật khẩu không khớp.");
        if (CommonPasswords.Contains(password) || password.Distinct().Count() == 1)
            throw new ValidationException("Mật khẩu quá phổ biến. Hãy chọn một cụm mật khẩu khác.");
    }
    public static void Token(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 4096)
            throw new ValidationException("Liên kết không hợp lệ.");
    }
}
