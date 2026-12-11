using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Interfaces.Services;
public interface IAccountSecurityService
{
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
}
