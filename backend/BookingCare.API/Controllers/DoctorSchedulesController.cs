using BookingCare.API.Models;
using BookingCare.Application.Common;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Schedules;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;

[ApiController, Route("api/doctor/schedules"), Authorize(Policy = PolicyNames.DoctorOnly)]
public sealed class DoctorSchedulesController(IScheduleService schedules, ITimeSlotService slots, ScheduleClock clock) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> List([FromQuery] ScheduleListQuery query, CancellationToken ct) =>
        Ok(await schedules.ListAsync(false, query.ToQuery(clock), ct));
    [HttpGet("{id:int}")] public async Task<IActionResult> Detail(int id, CancellationToken ct) =>
        Ok(await schedules.DetailAsync(false, id, ct));
    [HttpPost] public async Task<IActionResult> Create(CreateScheduleRequest request, CancellationToken ct)
    {
        var result = await schedules.CreateAsync(false, null, request, ct);
        return CreatedAtAction(nameof(Detail), new { id = result.Summary.Id }, result);
    }
    [HttpPost("batch")] public async Task<IActionResult> Batch(CreateBatchSchedulesRequest request, CancellationToken ct) =>
        StatusCode(201, await schedules.BatchAsync(false, null, request, ct));
    [HttpPut("{id:int}")] public async Task<IActionResult> Update(int id, UpdateScheduleRequest request, CancellationToken ct) =>
        Ok(await schedules.UpdateAsync(false, id, request, ct));
    [HttpPatch("{id:int}/status")] public async Task<IActionResult> Status(int id, UpdateScheduleStatusRequest request, CancellationToken ct) =>
        Ok(await schedules.StatusAsync(false, id, request, ct));
    [HttpPost("{id:int}/slots")] public async Task<IActionResult> Add(int id, AddTimeSlotsRequest request, CancellationToken ct) =>
        StatusCode(201, await slots.AddAsync(false, id, request, ct));
    [HttpDelete("{id:int}/slots/{slotId:int}")] public async Task<IActionResult> Delete(int id, int slotId, [FromQuery] string rowVersion, CancellationToken ct)
    { await slots.DeleteAsync(false, id, slotId, rowVersion, ct); return NoContent(); }
    [HttpPatch("{id:int}/slots/{slotId:int}/block")] public async Task<IActionResult> Block(int id, int slotId, BlockTimeSlotRequest request, CancellationToken ct) =>
        Ok(await slots.BlockAsync(false, id, [new(slotId, request.RowVersion)], true, request.BlockReason, ct));
    [HttpPatch("{id:int}/slots/{slotId:int}/unblock")] public async Task<IActionResult> Unblock(int id, int slotId, UnblockTimeSlotRequest request, CancellationToken ct) =>
        Ok(await slots.BlockAsync(false, id, [new(slotId, request.RowVersion)], false, null, ct));
    [HttpPatch("{id:int}/slots/batch-block")] public async Task<IActionResult> BatchBlock(int id, BatchBlockTimeSlotsRequest request, CancellationToken ct) =>
        Ok(await slots.BlockAsync(false, id, request.Slots, true, request.BlockReason, ct));
    [HttpPatch("{id:int}/slots/batch-unblock")] public async Task<IActionResult> BatchUnblock(int id, BatchUnblockTimeSlotsRequest request, CancellationToken ct) =>
        Ok(await slots.BlockAsync(false, id, request.Slots, false, null, ct));
}
