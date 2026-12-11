using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Interfaces.Services;
public interface IDoctorService
{
    Task<PagedResult<DoctorDto>> GetPublicAsync(DoctorQuery query,CancellationToken ct=default);
    Task<DoctorDto> GetPublicAsync(int id,CancellationToken ct=default);
    Task<PagedResult<DoctorProfileDto>> GetAdminAsync(DoctorQuery query,CancellationToken ct=default);
    Task<DoctorProfileDto> GetAdminAsync(int id,CancellationToken ct=default);
    Task<ProfileCreatedResponse> CreateAsync(CreateDoctorRequest request,CancellationToken ct=default);
    Task<ProfileCreatedResponse> FromUserAsync(int userId,CreateDoctorFromUserRequest request,CancellationToken ct=default);
    Task UpdateAsync(int id,DoctorFields request,CancellationToken ct=default);
    Task ChangeStateAsync(int id,string action,CancellationToken ct=default);
    Task<IReadOnlyList<DoctorSpecialtyDto>> SpecialtiesAsync(int id,CancellationToken ct=default);
    Task ChangeSpecialtyAsync(int id,int specialtyId,string action,CancellationToken ct=default);
    Task<DoctorProfileDto> MeAsync(CancellationToken ct=default);
    Task UpdateBiographyAsync(UpdateDoctorBiographyRequest request,CancellationToken ct=default);
}

