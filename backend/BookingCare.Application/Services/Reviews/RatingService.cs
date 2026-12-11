using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
namespace BookingCare.Application.Services.Reviews;
public sealed class RatingService(IReviewRepository reviews,IDoctorRepository doctors,ReviewAccess access):IRatingService
{
    public async Task<DoctorRatingSummaryDto> GetDoctorRatingSummaryAsync(int? publicDoctorId,CancellationToken ct=default)
    {
        int id;
        if(publicDoctorId.HasValue)
        {id=publicDoctorId.Value;ReviewValidation.Id(id);if(!await doctors.IsPublicEligibleAsync(id,ct))throw new NotFoundException("Không tìm thấy bác sĩ.","DOCTOR_NOT_FOUND");}
        else id=(await access.ScopeAsync(ReviewAudience.Doctor,false,ct)).ProfileId!.Value;
        return await reviews.GetRatingSummaryAsync(id,ct);
    }
}
