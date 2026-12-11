using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.Exceptions;
namespace BookingCare.Application.Validators.Auth;

public sealed class RegisterRequestValidator(AuthSettings settings)
{
    public void Validate(RegisterRequest request)
    {
        if (request is null) throw new ValidationException();
        AuthValidation.Email(request.Email);
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 100) throw new ValidationException("Họ tên bắt buộc, tối đa 100 ký tự.");
        if (request.PhoneNumber?.Length > 20) throw new ValidationException("Số điện thoại tối đa 20 ký tự.");
        AuthValidation.Password(request.Password, request.ConfirmPassword, settings);
    }
}
