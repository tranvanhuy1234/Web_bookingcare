using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IAppointmentRepository : IAddRepository<Appointment>, IUpdateRepository<Appointment>
{
    Task LockAsync(int id, CancellationToken ct = default);
    Task<Appointment?> GetWorkflowAsync(int id, bool tracking = false, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken ct = default);
    Task<bool> IsSlotOccupiedAsync(int slotId, int? excludeId = null, CancellationToken ct = default);
    void ExpectVersion(Appointment appointment, byte[] version);
    Task<BookingCare.Application.DTOs.Appointments.AppointmentSnapshot?> GetSnapshotAsync(int id, bool includePatient, CancellationToken ct = default);
    Task<PagedResult<BookingCare.Application.DTOs.Appointments.AppointmentSnapshot>> SearchManagementAsync(AppointmentQueryParams query, bool includePatient, DateOnly today, TimeOnly now, CancellationToken ct = default);
    Task<Appointment?> GetByIdAsync(int id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<Appointment?> GetByCodeAsync(string code, bool tracking = false, CancellationToken cancellationToken = default);
    Task<PagedResult<Appointment>> GetByPatientIdAsync(int patientId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<PagedResult<Appointment>> GetByDoctorIdAsync(int doctorId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<PagedResult<Appointment>> GetByTimeSlotIdAsync(int timeSlotId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<bool> IsTimeSlotBookedAsync(int timeSlotId, CancellationToken cancellationToken = default);
    Task<bool> HasOverlappingAppointmentAsync(int patientId, DateOnly workDate, TimeOnly start, TimeOnly end, int? excludeAppointmentId = null, CancellationToken cancellationToken = default);
    Task<PagedResult<Appointment>> SearchAsync(AppointmentQuery query, CancellationToken cancellationToken = default);
}
