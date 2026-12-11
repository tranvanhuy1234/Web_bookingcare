using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Specialties;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Models.Storage;
namespace BookingCare.Application.Interfaces.Services;
public interface ISpecialtyService
{
    Task<PagedResult<SpecialtyDto>> GetPublicSpecialtiesAsync(SpecialtyQueryParams query, CancellationToken ct = default);
    Task<SpecialtyDetailDto> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<PagedResult<AdminSpecialtyDto>> GetSpecialtiesAsync(SpecialtyQueryParams query, CancellationToken ct = default);
    Task<AdminSpecialtyDetailDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<AdminSpecialtyDetailDto> CreateAsync(CreateSpecialtyRequest request, CancellationToken ct = default);
    Task<AdminSpecialtyDetailDto> UpdateAsync(int id, UpdateSpecialtyRequest request, CancellationToken ct = default);
    Task ActivateAsync(int id, CancellationToken ct = default);
    Task DeactivateAsync(int id, CancellationToken ct = default);
    Task SoftDeleteAsync(int id, CancellationToken ct = default);
    Task RestoreAsync(int id, CancellationToken ct = default);
    Task<SpecialtyImageResponse> UploadImageAsync(int id, FileUploadRequest request, CancellationToken ct = default);
    Task RemoveImageAsync(int id, CancellationToken ct = default);
}

