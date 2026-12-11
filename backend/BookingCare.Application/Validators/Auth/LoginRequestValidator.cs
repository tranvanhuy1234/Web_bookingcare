using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.Exceptions;
namespace BookingCare.Application.Validators.Auth;

public sealed class LoginRequestValidator(AuthSettings settings)
{
    public void Validate(LoginRequest request)
    {
        if (request is null) throw new ValidationException();
        AuthValidation.Email(request.Email);
        if (string.IsNullOrEmpty(request.Password) || request.Password.Length > settings.MaximumPasswordLength) throw new ValidationException("Vui lòng nhập mật khẩu hợp lệ.");
    }
}
