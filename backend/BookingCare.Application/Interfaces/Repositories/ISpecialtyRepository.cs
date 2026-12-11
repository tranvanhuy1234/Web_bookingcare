using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface ISpecialtyRepository : IAddRepository<Specialty>, IUpdateRepository<Specialty>
{
    Task LockCatalogAsync(CancellationToken ct = default);
    Task LockAsync(int id, CancellationToken ct = default);
    string? UniqueConflictCode(Exception exception);
    Task<Specialty?> GetForManagementAsync(int id, bool tracking = false, CancellationToken ct = default);
    Task<bool> HasActiveDoctorsAsync(int id, CancellationToken ct = default);
    Task<bool> HasPendingAppointmentsAsync(int id, CancellationToken ct = default);
    Task<bool> ImageReferencedAsync(string url, CancellationToken ct = default);
    Task<PagedResult<BookingCare.Application.DTOs.Specialties.SpecialtyDto>> SearchPublicAsync(SpecialtyQueryParams query, CancellationToken ct = default);
    Task<PagedResult<BookingCare.Application.DTOs.Specialties.AdminSpecialtyDto>> SearchAdminAsync(SpecialtyQueryParams query, CancellationToken ct = default);
    Task<BookingCare.Application.DTOs.Specialties.SpecialtyDetailDto?> GetPublicDetailAsync(string slug, CancellationToken ct = default);
    Task<BookingCare.Application.DTOs.Specialties.AdminSpecialtyDetailDto?> GetAdminDetailAsync(int id, CancellationToken ct = default);
    Task<Specialty?> GetByIdAsync(int id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<Specialty?> GetBySlugAsync(string slug, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SpecialtySummary>> GetActiveAsync(int limit = 100, CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(string slug, int? excludeId = null, CancellationToken cancellationToken = default);
}
