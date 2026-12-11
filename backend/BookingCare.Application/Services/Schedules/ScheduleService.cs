using BookingCare.Application.Common;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Schedules;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Common;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Options;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Schedules;

public sealed class ScheduleService(IDoctorScheduleRepository schedules, ITimeSlotRepository slots, IDoctorRepository doctors,
    ITimeSlotGenerator generator, ScheduleAccess access, ScheduleClock clock, ScheduleOptions options) : IScheduleService
{
    public async Task<PagedResult<ScheduleDto>> ListAsync(bool admin, ScheduleQueryParams q, CancellationToken ct = default)
    {
        if (q.ToDate < q.FromDate || q.ToDate.DayNumber - q.FromDate.DayNumber > 365 || q.Keyword?.Length > 200 ||
            q.DoctorId is <= 0 || q.SpecialtyId is <= 0 ||
            q.SortBy is not ("WorkDate" or "CreatedAt" or "DoctorName") || q.SortDirection is not ("ASC" or "DESC"))
            throw new ValidationException("Bộ lọc lịch không hợp lệ; khoảng ngày tối đa 366 ngày.");
        if (admin) await access.AdminAsync(ct);
        else q = q with { DoctorId = await access.DoctorAsync(false, null, ct), SpecialtyId = null, Keyword = null };
        var now = clock.Now;
        return await schedules.SearchManagementAsync(q, now.Date, now.Time, ct);
    }
    public async Task<ScheduleDetailDto> DetailAsync(bool admin, int id, CancellationToken ct = default) =>
        await access.DetailAsync(await access.ScheduleAsync(admin, id, false, ct), ct);
    public async Task<ScheduleDetailDto> CreateAsync(bool admin, int? doctorId, CreateScheduleRequest r, CancellationToken ct = default)
    {
        ScheduleRules.Note(r.Note); clock.WorkDate(r.WorkDate);
        var generated = generator.Generate(r.TimeRanges);
        ValidateFuture(r.WorkDate, generated);
        var did = await access.DoctorAsync(admin, doctorId, ct);
        var schedule = await access.MutateAsync(admin, did, null, async () =>
        {
            await access.EligibleAsync(did, ct);
            clock.WorkDate(r.WorkDate); ValidateFuture(r.WorkDate, generated);
            if (await schedules.ScheduleExistsAsync(did, r.WorkDate, cancellationToken: ct))
                throw new ConflictException("Lịch ngày này đã tồn tại; hãy bổ sung giờ hoặc kích hoạt.", "SCHEDULE_ALREADY_EXISTS");
            var s = New(did, r.WorkDate, generated, r.Note);
            await schedules.AddAsync(s, ct);
            return s;
        }, ct);
        return await DetailAsync(admin, schedule.Id, ct);
    }
    public async Task<BatchScheduleResultDto> BatchAsync(bool admin, int? doctorId, CreateBatchSchedulesRequest r, CancellationToken ct = default)
    {
        ScheduleRules.Note(r.Note);
        if (r.ToDate < r.FromDate || r.ToDate.DayNumber - r.FromDate.DayNumber >= options.MaxBatchDays ||
            r.DaysOfWeek is null || r.DaysOfWeek.Length is < 1 or > 7 || r.DaysOfWeek.Any(d => !Enum.IsDefined(d)) ||
            r.DaysOfWeek.Distinct().Count() != r.DaysOfWeek.Length)
            throw new ValidationException("Khoảng tạo lịch tối đa 31 ngày và phải chọn các thứ khác nhau.", "INVALID_BATCH_DATE_RANGE");
        clock.WorkDate(r.FromDate); clock.WorkDate(r.ToDate);
        var dates = Enumerable.Range(0, r.ToDate.DayNumber - r.FromDate.DayNumber + 1).Select(i => r.FromDate.AddDays(i)).Where(d => r.DaysOfWeek.Contains(d.DayOfWeek)).ToArray();
        if (dates.Length == 0) throw new ValidationException("Không có ngày phù hợp với thứ đã chọn.", "INVALID_BATCH_DATE_RANGE");
        var generated = generator.Generate(r.TimeRanges);
        foreach (var d in dates) ValidateFuture(d, generated);
        var did = await access.DoctorAsync(admin, doctorId, ct);
        return await access.MutateAsync(admin, did, null, async () =>
        {
            await access.EligibleAsync(did, ct);
            foreach (var d in dates) { clock.WorkDate(d); ValidateFuture(d, generated); }
            var existing = await schedules.GetExistingDatesAsync(did, dates, ct);
            if (existing.Count > 0) throw new ConflictException("Các ngày đã có lịch: " + string.Join(", ", existing.Select(d => d.ToString("yyyy-MM-dd"))), "SCHEDULE_ALREADY_EXISTS");
            await schedules.AddRangeAsync(dates.Select(d => New(did, d, generated, r.Note)), ct);
            return new BatchScheduleResultDto(dates.Length, dates.Length * generated.Count, dates);
        }, ct);
    }
    public async Task<ScheduleDetailDto> UpdateAsync(bool admin, int id, UpdateScheduleRequest r, CancellationToken ct = default)
    {
        ScheduleRules.Note(r.Note); ScheduleRules.Version(r.RowVersion);
        var original = await access.ScheduleAsync(admin, id, false, ct);
        await access.MutateAsync(admin, original.DoctorId, id, async () =>
        {
            var s = await access.ScheduleAsync(admin, id, true, ct);
            ScheduleRules.Match(s.RowVersion, r.RowVersion); schedules.ExpectVersion(s, ScheduleRules.Version(r.RowVersion));
            s.Note = r.Note?.Trim(); access.Touch(s); return true;
        }, ct);
        return await DetailAsync(admin, id, ct);
    }
    public async Task<ScheduleDetailDto> StatusAsync(bool admin, int id, UpdateScheduleStatusRequest r, CancellationToken ct = default)
    {
        ScheduleRules.Version(r.RowVersion);
        var original = await access.ScheduleAsync(admin, id, false, ct);
        await access.MutateAsync(admin, original.DoctorId, id, async () =>
        {
            var s = await access.ScheduleAsync(admin, id, true, ct);
            ScheduleRules.Match(s.RowVersion, r.RowVersion); schedules.ExpectVersion(s, ScheduleRules.Version(r.RowVersion));
            if (r.IsActive)
            {
                await access.EligibleAsync(s.DoctorId, ct); clock.WorkDate(s.WorkDate);
                if (!s.TimeSlots.Any(t => clock.IsFuture(s.WorkDate, t.StartTime)))
                    throw new ConflictException("Lịch không còn khung giờ tương lai.", "SCHEDULE_NO_FUTURE_SLOTS");
            }
            else if (await schedules.HasPendingAppointmentsAsync(id, ct))
                throw new ConflictException("Lịch còn cuộc hẹn Pending hoặc Confirmed.", "SCHEDULE_HAS_PENDING_APPOINTMENTS");
            s.IsActive = r.IsActive; access.Touch(s); return true;
        }, ct);
        return await DetailAsync(admin, id, ct);
    }
    public async Task<IReadOnlyList<AvailableDateDto>> AvailableDatesAsync(int doctorId, DateOnly? fromDate, DateOnly? toDate, CancellationToken ct = default)
    {
        var today = clock.Now.Date;
        var from = fromDate ?? today;
        var to = toDate ?? from.AddDays(Math.Min(6, Math.Max(0, options.MaxScheduleDaysAhead - (from.DayNumber - today.DayNumber))));
        if (to < from || to.DayNumber - from.DayNumber >= 31)
            throw new ValidationException("Khoảng xem ngày trống tối đa 31 ngày.");
        clock.WorkDate(from); clock.WorkDate(to); await PublicAsync(doctorId, ct);
        var now = clock.Now;
        return await schedules.AvailableDatesAsync(doctorId, from, to, now.Date, now.Time, ct);
    }
    public async Task<IReadOnlyList<AvailableTimeSlotDto>> AvailableSlotsAsync(int doctorId, DateOnly date, CancellationToken ct = default)
    {
        clock.WorkDate(date); await PublicAsync(doctorId, ct);
        var now = clock.Now;
        return await slots.AvailableAsync(doctorId, date, now.Date, now.Time, ct);
    }
    private async Task PublicAsync(int id, CancellationToken ct)
    { if (!await doctors.IsPublicEligibleAsync(id, ct)) throw new NotFoundException("Không tìm thấy bác sĩ.", "DOCTOR_NOT_FOUND"); }
    private void ValidateFuture(DateOnly date, IReadOnlyList<TimeRangeRequest> ranges)
    {
        if (ranges.Any(r => !clock.IsFuture(date, r.StartTime))) throw new ValidationException("Tất cả khung giờ phải chưa bắt đầu.", "TIME_SLOT_EXPIRED");
    }
    private static DoctorSchedule New(int doctorId, DateOnly date, IReadOnlyList<TimeRangeRequest> ranges, string? note) =>
        new() { DoctorId = doctorId, WorkDate = date, Note = note?.Trim(), IsActive = true,
            TimeSlots = ranges.Select(r => new TimeSlot { StartTime = r.StartTime, EndTime = r.EndTime }).ToList() };
}
