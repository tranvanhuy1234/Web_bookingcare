using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.Exceptions;
namespace BookingCare.Application.Validators.Auth;

public sealed class ForgotPasswordRequestValidator
{
    public void Validate(ForgotPasswordRequest request)
    {
        if (request is null) throw new ValidationException();
        AuthValidation.Email(request.Email);
    }
}
