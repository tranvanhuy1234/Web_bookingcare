using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class TimeSlotRepository(AppDbContext context) : EntityRepository<TimeSlot, int>(context), ITimeSlotRepository
{
    public void ExpectVersion(TimeSlot slot, byte[] version) => Context.Entry(slot).Property(s => s.RowVersion).OriginalValue = version;
    public void DeleteUnused(TimeSlot slot) => Context.TimeSlots.Remove(slot);
    public async Task<IReadOnlyList<int>> OccupiedIdsAsync(int scheduleId, CancellationToken ct = default) =>
        await Query().Where(t => t.DoctorScheduleId == scheduleId && t.Appointments.Any(a => AppointmentStates.Occupying.Contains(a.Status))).Select(t => t.Id).ToListAsync(ct);
    public async Task<IReadOnlyList<BookingCare.Application.DTOs.Schedules.AvailableTimeSlotDto>> AvailableAsync(int doctorId, DateOnly date, DateOnly today, TimeOnly now, CancellationToken ct = default)
    {
        var eligible = Context.Doctors.Where(DoctorRepository.PublicEligible).Select(d => d.Id);
        return await Query().Where(t => t.DoctorSchedule.DoctorId == doctorId && eligible.Contains(doctorId) &&
            t.DoctorSchedule.WorkDate == date && t.DoctorSchedule.IsActive && !t.IsBlocked &&
            (date > today || date == today && t.StartTime > now) && !t.Appointments.Any(a => AppointmentStates.Occupying.Contains(a.Status)))
            .OrderBy(t => t.StartTime).Select(t => new BookingCare.Application.DTOs.Schedules.AvailableTimeSlotDto(t.Id, t.StartTime, t.EndTime)).ToListAsync(ct);
    }
    public async Task<IReadOnlyList<TimeSlot>> GetByScheduleIdAsync(int scheduleId, bool tracking = false, CancellationToken cancellationToken = default) =>
        await Query(tracking).Where(x => x.DoctorScheduleId == scheduleId).OrderBy(x => x.StartTime).ThenBy(x => x.Id).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TimeSlot>> GetAvailableSlotsAsync(int doctorId, DateOnly workDate, CancellationToken cancellationToken = default) =>
        await Query().Where(x => x.DoctorSchedule.DoctorId == doctorId && x.DoctorSchedule.WorkDate == workDate &&
            !x.IsBlocked && x.DoctorSchedule.IsActive && x.DoctorSchedule.Doctor.IsActive && !x.DoctorSchedule.Doctor.IsDeleted &&
            x.DoctorSchedule.Doctor.User.IsActive && !x.DoctorSchedule.Doctor.User.IsDeleted &&
            !x.Appointments.Any(a => AppointmentStates.Occupying.Contains(a.Status)))
            .OrderBy(x => x.StartTime).ThenBy(x => x.Id).ToListAsync(cancellationToken);

    public Task<TimeSlot?> GetWithScheduleAsync(int id, bool tracking = false, CancellationToken cancellationToken = default) =>
        Query(tracking).Include(x => x.DoctorSchedule).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    // Bao gồm mọi lịch sử Appointment, không chỉ bản ghi đang chiếm chỗ.
    public Task<bool> HasAppointmentsAsync(int timeSlotId, CancellationToken cancellationToken = default) =>
        Context.Appointments.AnyAsync(x => x.TimeSlotId == timeSlotId, cancellationToken);
}
