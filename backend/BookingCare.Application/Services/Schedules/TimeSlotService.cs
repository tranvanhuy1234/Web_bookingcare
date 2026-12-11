using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Schedules;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Common;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
namespace BookingCare.Application.Services.Schedules;

public sealed class TimeSlotService(IDoctorScheduleRepository schedules, ITimeSlotRepository slots, ITimeSlotGenerator generator,
    ScheduleAccess access, ScheduleClock clock) : ITimeSlotService
{
    public async Task<ScheduleDetailDto> AddAsync(bool admin, int id, AddTimeSlotsRequest r, CancellationToken ct = default)
    {
        ScheduleRules.Version(r.ScheduleRowVersion);
        var generated = generator.Generate(r.TimeRanges);
        var original = await access.ScheduleAsync(admin, id, false, ct);
        await access.MutateAsync(admin, original.DoctorId, id, async () =>
        {
            var s = await access.ScheduleAsync(admin, id, true, ct);
            await access.EligibleAsync(s.DoctorId, ct); ScheduleAccess.Active(s);
            clock.WorkDate(s.WorkDate); ScheduleRules.Match(s.RowVersion, r.ScheduleRowVersion);
            if (generated.Any(r => !clock.IsFuture(s.WorkDate, r.StartTime))) throw new ConflictException("Có giờ đã bắt đầu.", "TIME_SLOT_EXPIRED");
            if (generated.Any(r => s.TimeSlots.Any(t => r.StartTime < t.EndTime && t.StartTime < r.EndTime)))
                throw new ConflictException("Khoảng giờ trùng với khung giờ hiện có.", "TIME_SLOT_ALREADY_EXISTS");
            schedules.ExpectVersion(s, ScheduleRules.Version(r.ScheduleRowVersion));
            foreach (var r in generated) s.TimeSlots.Add(new() { StartTime = r.StartTime, EndTime = r.EndTime });
            access.Touch(s); return true;
        }, ct);
        return await access.DetailAsync(await access.ScheduleAsync(admin, id, false, ct), ct);
    }
    public async Task DeleteAsync(bool admin, int id, int slotId, string rowVersion, CancellationToken ct = default)
    {
        ScheduleRules.Version(rowVersion);
        var original = await access.ScheduleAsync(admin, id, false, ct);
        await access.MutateAsync(admin, original.DoctorId, id, async () =>
        {
            var s = await access.ScheduleAsync(admin, id, true, ct);
            var t = s.TimeSlots.SingleOrDefault(t => t.Id == slotId) ?? throw new NotFoundException("Không tìm thấy khung giờ trong lịch.", "TIME_SLOT_NOT_FOUND");
            access.Future(s, t); ScheduleRules.Match(t.RowVersion, rowVersion);
            if (await slots.HasAppointmentsAsync(slotId, ct)) throw new ConflictException("Khung giờ đã từng được sử dụng; có thể khóa thay vì xóa.", "TIME_SLOT_HAS_HISTORY");
            slots.ExpectVersion(t, ScheduleRules.Version(rowVersion)); slots.DeleteUnused(t); access.Touch(s); return true;
        }, ct);
    }
    public async Task<ScheduleDetailDto> BlockAsync(bool admin, int id, SlotVersionRequest[] selected, bool block, string? reason, CancellationToken ct = default)
    {
        ScheduleRules.Slots(selected);
        var normalized = block ? ScheduleRules.Reason(reason) : null;
        var original = await access.ScheduleAsync(admin, id, false, ct);
        await access.MutateAsync(admin, original.DoctorId, id, async () =>
        {
            var s = await access.ScheduleAsync(admin, id, true, ct); ScheduleAccess.Active(s);
            var occupied = (await slots.OccupiedIdsAsync(id, ct)).ToHashSet();
            var validated = selected.Select(v =>
            {
                var t = s.TimeSlots.SingleOrDefault(t => t.Id == v.SlotId) ?? throw new NotFoundException("Khung giờ không thuộc lịch.", "TIME_SLOT_NOT_FOUND");
                access.Future(s, t); ScheduleRules.Match(t.RowVersion, v.RowVersion);
                if (occupied.Contains(t.Id)) throw new ConflictException("Khung giờ đang có lịch hẹn.", "TIME_SLOT_OCCUPIED");
                if (t.IsBlocked == block) throw new ConflictException(block ? "Khung giờ đã khóa." : "Khung giờ đã mở.", block ? "TIME_SLOT_BLOCKED" : "TIME_SLOT_ALREADY_UNBLOCKED");
                return (Slot: t, Version: ScheduleRules.Version(v.RowVersion));
            }).ToArray();
            foreach (var item in validated)
            { slots.ExpectVersion(item.Slot, item.Version); item.Slot.IsBlocked = block; item.Slot.BlockReason = normalized; slots.Update(item.Slot, t => t.IsBlocked, t => t.BlockReason); }
            access.Touch(s); return true;
        }, ct);
        return await access.DetailAsync(await access.ScheduleAsync(admin, id, false, ct), ct);
    }
}
