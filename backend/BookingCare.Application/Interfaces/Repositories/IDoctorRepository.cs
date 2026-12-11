using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IDoctorRepository : IAddRepository<Doctor>, IUpdateRepository<Doctor>
{
    Task<bool> IsPublicEligibleAsync(int id, CancellationToken ct = default);
    Task LockAsync(int id,CancellationToken ct=default);
    Task<Doctor?> GetManagementAsync(int id,bool tracking=false,CancellationToken ct=default);
    Task<IReadOnlyList<DoctorSpecialty>> GetLinksAsync(int id,bool tracking=false,CancellationToken ct=default);
    Task<bool> HasPendingAppointmentsAsync(int id,int? specialtyId=null,CancellationToken ct=default);
    Task<bool> HasFutureSchedulesAsync(int id,DateOnly today,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.Profiles.DoctorProfileDto?> GetProfileAsync(int id,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.Profiles.DoctorDto?> GetPublicProfileAsync(int id,CancellationToken ct=default);
    Task<PagedResult<BookingCare.Application.DTOs.Profiles.DoctorDto>> SearchPublicAsync(DoctorQuery query,CancellationToken ct=default);
    Task<PagedResult<BookingCare.Application.DTOs.Profiles.DoctorProfileDto>> SearchManagementAsync(DoctorQuery query,CancellationToken ct=default);
    Task<Doctor?> GetByIdAsync(int id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<Doctor?> GetByUserIdAsync(int userId, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default);
    Task<DoctorSummary?> GetWithSpecialtiesAsync(int id, bool includeDeleted = false, CancellationToken cancellationToken = default);
    Task<PagedResult<DoctorSummary>> GetBySpecialtyIdAsync(int specialtyId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<PagedResult<DoctorSummary>> SearchAsync(DoctorQuery query, CancellationToken cancellationToken = default);
    Task AddSpecialtyAsync(DoctorSpecialty doctorSpecialty, CancellationToken cancellationToken = default);
}
