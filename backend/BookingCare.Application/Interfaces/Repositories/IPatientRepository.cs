using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IPatientRepository : IAddRepository<Patient>, IUpdateRepository<Patient>
{
    Task<BookingCare.Application.DTOs.Appointments.BookingPatient?> GetBookingProfileAsync(int id, CancellationToken ct = default);
    Task LockAsync(int id,CancellationToken ct=default);
    Task<Patient?> GetManagementAsync(int id,bool tracking=false,CancellationToken ct=default);
    Task<bool> HasPendingAppointmentsAsync(int id,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.Profiles.PatientProfileDto?> GetProfileAsync(int id,CancellationToken ct=default);
    Task<PagedResult<BookingCare.Application.DTOs.Profiles.PatientProfileDto>> SearchManagementAsync(PatientQuery query,CancellationToken ct=default);
    Task<Patient?> GetByIdAsync(int id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<Patient?> GetByUserIdAsync(int userId, bool includeDeletedUser = false, bool tracking = false, CancellationToken cancellationToken = default);
    Task<PatientSummary?> GetWithUserAsync(int id, bool includeDeletedUser = false, CancellationToken cancellationToken = default);
    Task<PagedResult<PatientSummary>> SearchAsync(PatientQuery query, CancellationToken cancellationToken = default);
}
