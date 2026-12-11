using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Schedules;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Services.Users;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Schedules;

// Shared authorization, transaction boundary and lock order for schedule/slot mutations.
public sealed class ScheduleAccess(IDoctorRepository doctors, IDoctorScheduleRepository schedules, ITimeSlotRepository slots,
    IUserRepository users, ISpecialtyRepository specialties, IAuthSecurityStore security, UserManagementGuard guard,
    IUnitOfWork work, ISchedulePersistenceErrors errors, ScheduleClock clock, TimeProvider time)
{
    public async Task<int> DoctorAsync(bool admin, int? target, CancellationToken ct)
    {
        if (admin)
        {
            await guard.AdminAsync(ct);
            if (target is not > 0) throw new ValidationException("Cần chọn bác sĩ.");
            if (await doctors.GetManagementAsync(target.Value, ct: ct) is null) throw new NotFoundException("Không tìm thấy bác sĩ.", "DOCTOR_NOT_FOUND");
            return target.Value;
        }
        var current = await guard.CurrentAsync(ct);
        if (!current.UserRoles.Any(r => r.Role.Name == "Doctor")) throw new ForbiddenException();
        var d = await doctors.GetByUserIdAsync(current.Id, cancellationToken: ct) ?? throw new ForbiddenException("Không có hồ sơ bác sĩ.");
        await EligibleAsync(d.Id, ct);
        return d.Id;
    }
    public async Task EligibleAsync(int id, CancellationToken ct)
    {
        if (!await doctors.IsPublicEligibleAsync(id, ct)) throw new ConflictException("Bác sĩ chưa đủ điều kiện quản lý lịch.", "DOCTOR_NOT_ELIGIBLE");
    }
    public Task AdminAsync(CancellationToken ct) => guard.AdminAsync(ct);
    public async Task<DoctorSchedule> ScheduleAsync(bool admin, int id, bool tracking, CancellationToken ct)
    {
        var s = await schedules.GetWithTimeSlotsAsync(id, tracking, ct) ?? throw new NotFoundException("Không tìm thấy lịch.", "SCHEDULE_NOT_FOUND");
        if (admin) await guard.AdminAsync(ct);
        else if (s.DoctorId != await DoctorAsync(false, null, ct)) throw new NotFoundException("Không tìm thấy lịch.", "SCHEDULE_NOT_FOUND");
        return s;
    }
    public async Task<T> MutateAsync<T>(bool admin, int doctorId, int? scheduleId, Func<Task<T>> action, CancellationToken ct)
    {
        try
        {
            await work.BeginTransactionAsync(cancellationToken: ct);
            await users.LockAdministrationAsync(ct);
            await doctors.LockAsync(doctorId, ct);
            var links = await doctors.GetLinksAsync(doctorId, ct: ct);
            foreach (var id in links.Where(l => l.IsPrimary && l.IsActive).Select(l => l.SpecialtyId).Distinct().Order())
                await specialties.LockAsync(id, ct);
            if (scheduleId.HasValue) await schedules.LockAsync(scheduleId.Value, ct);
            var doctor = await doctors.GetManagementAsync(doctorId, ct: ct) ?? throw new NotFoundException("Không tìm thấy bác sĩ.", "DOCTOR_NOT_FOUND");
            foreach (var id in new[] { guard.CurrentId, doctor.UserId }.Distinct().Order()) await security.LockUserAsync(id, ct);
            if (admin) await guard.AdminAsync(ct); else if (doctorId != await DoctorAsync(false, null, ct)) throw new ForbiddenException();
            var result = await action();
            await work.SaveChangesAsync(ct);
            await work.CommitTransactionAsync(ct);
            return result;
        }
        catch (Exception error)
        {
            if (work.HasActiveTransaction) await work.RollbackTransactionAsync(CancellationToken.None);
            if (errors.IsConcurrency(error)) throw new ConflictException("Dữ liệu đã thay đổi. Vui lòng tải lại.", "CONCURRENCY_CONFLICT");
            if (errors.IsUnique(error)) throw new ConflictException("Ngày làm việc hoặc giờ bắt đầu đã tồn tại.", "SCHEDULE_OR_SLOT_ALREADY_EXISTS");
            if (errors.IsForeignKey(error)) throw new ConflictException("Khung giờ có dữ liệu tham chiếu; không thể xóa.", "TIME_SLOT_HAS_HISTORY");
            throw;
        }
    }
    public void Touch(DoctorSchedule s)
    {
        s.UpdatedAt = time.GetUtcNow().UtcDateTime;
        schedules.Update(s, x => x.UpdatedAt);
    }
    public void Future(DoctorSchedule s, TimeSlot slot)
    {
        if (!clock.IsFuture(s.WorkDate, slot.StartTime)) throw new ConflictException("Khung giờ đã bắt đầu.", "TIME_SLOT_EXPIRED");
    }
    public static void Active(DoctorSchedule s)
    { if (!s.IsActive) throw new ConflictException("Lịch đang ngừng hoạt động.", "SCHEDULE_INACTIVE"); }
    public async Task<ScheduleDetailDto> DetailAsync(DoctorSchedule s, CancellationToken ct)
    {
        var occupied = (await slots.OccupiedIdsAsync(s.Id, ct)).ToHashSet();
        var eligible = s.IsActive && await doctors.IsPublicEligibleAsync(s.DoctorId, ct);
        var now = clock.Now;
        return BookingCare.Application.Mappings.ScheduleMappings.Detail(s, occupied, eligible, now.Date, now.Time);
    }
}
