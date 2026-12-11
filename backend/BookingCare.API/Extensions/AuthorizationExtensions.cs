using BookingCare.Application.Constants;
using Microsoft.AspNetCore.Authorization;
namespace BookingCare.API.Extensions;
public static class AuthorizationExtensions
{
    public static IServiceCollection AddBookingAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            options.AddPolicy(PolicyNames.AdminOnly, p => p.RequireAuthenticatedUser().RequireRole(RoleNames.Admin));
            options.AddPolicy(PolicyNames.DoctorOnly, p => p.RequireAuthenticatedUser().RequireRole(RoleNames.Doctor));
            options.AddPolicy(PolicyNames.PatientOnly, p => p.RequireAuthenticatedUser().RequireRole(RoleNames.Patient));
            options.AddPolicy(PolicyNames.DoctorOrAdmin, p => p.RequireAuthenticatedUser().RequireRole(RoleNames.Doctor, RoleNames.Admin));
        });
        return services;
    }
}
