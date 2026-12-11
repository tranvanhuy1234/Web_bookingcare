using BookingCare.Application.DTOs.Schedules;
namespace BookingCare.Application.Interfaces.Services;
public interface ITimeSlotService
{
    Task<ScheduleDetailDto> AddAsync(bool admin, int id, AddTimeSlotsRequest request, CancellationToken ct = default);
    Task DeleteAsync(bool admin, int id, int slotId, string rowVersion, CancellationToken ct = default);
    Task<ScheduleDetailDto> BlockAsync(bool admin, int id, SlotVersionRequest[] slots, bool block, string? reason, CancellationToken ct = default);
}
