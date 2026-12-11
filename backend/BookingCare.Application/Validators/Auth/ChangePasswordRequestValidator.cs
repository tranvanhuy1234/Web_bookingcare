using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.Exceptions;
namespace BookingCare.Application.Validators.Auth;

public sealed class ChangePasswordRequestValidator(AuthSettings settings)
{
    public void Validate(ChangePasswordRequest request)
    {
        if (request is null) throw new ValidationException();
        if (string.IsNullOrEmpty(request.CurrentPassword) || request.CurrentPassword.Length > settings.MaximumPasswordLength) throw new ValidationException("Mật khẩu hiện tại không hợp lệ.");
        AuthValidation.Password(request.NewPassword, request.ConfirmPassword, settings);
    }
}
