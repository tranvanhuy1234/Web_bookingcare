using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.Exceptions;
namespace BookingCare.Application.Validators.Auth;

public sealed class ResetPasswordRequestValidator(AuthSettings settings)
{
    public void Validate(ResetPasswordRequest request)
    {
        if (request is null) throw new ValidationException();
        AuthValidation.Email(request.Email);
        AuthValidation.Token(request.Token);
        AuthValidation.Password(request.NewPassword, request.ConfirmPassword, settings);
    }
}
