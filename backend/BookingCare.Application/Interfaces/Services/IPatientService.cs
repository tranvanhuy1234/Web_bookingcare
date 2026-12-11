using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Interfaces.Services;
public interface IPatientService
{
    Task<PagedResult<PatientProfileDto>> SearchAsync(PatientQuery query,CancellationToken ct=default);
    Task<PatientProfileDto> GetAsync(int id,CancellationToken ct=default);
    Task<ProfileCreatedResponse> CreateAsync(CreatePatientRequest request,CancellationToken ct=default);
    Task<ProfileCreatedResponse> FromUserAsync(int userId,UpdatePatientRequest request,CancellationToken ct=default);
    Task UpdateAsync(int id,UpdatePatientRequest request,CancellationToken ct=default);
    Task ChangeStateAsync(int id,bool active,CancellationToken ct=default);
    Task<PatientProfileDto> MeAsync(CancellationToken ct=default);
    Task UpdateMeAsync(UpdatePatientRequest request,CancellationToken ct=default);
}

