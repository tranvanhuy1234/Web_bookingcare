using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Tests.UnitTests.Schedules;

public sealed class SchedulePersistenceMetadataTests
{
    [Fact] public void Client_versions_are_original_values_and_parent_touch_is_modified()
    {
        // Metadata/tracker only. This connection is never opened and no database is created.
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost;Database=MetadataOnly;Integrated Security=True;TrustServerCertificate=True;").Options);
        var current = new byte[] {0,0,0,0,0,0,0,2}; var previous = ScheduleHarness.Version;
        var schedule = new DoctorSchedule {Id=1,DoctorId=2,WorkDate=new(2026,12,10),RowVersion=current};
        context.Attach(schedule);
        var schedules = new DoctorScheduleRepository(context);
        schedules.ExpectVersion(schedule, previous);
        schedules.Update(schedule, s => s.UpdatedAt);
        Assert.Equal(previous,context.Entry(schedule).Property(s=>s.RowVersion).OriginalValue);
        Assert.Equal(current,context.Entry(schedule).Property(s=>s.RowVersion).CurrentValue);
        Assert.True(context.Entry(schedule).Property(s=>s.UpdatedAt).IsModified);
        var slot = new TimeSlot {Id=1,DoctorScheduleId=1,StartTime=new(8,0),EndTime=new(8,30),RowVersion=current};
        context.Attach(slot);
        var slots = new TimeSlotRepository(context);
        slots.ExpectVersion(slot,previous); slots.DeleteUnused(slot);
        Assert.Equal(EntityState.Deleted,context.Entry(slot).State);
        Assert.Equal(previous,context.Entry(slot).Property(s=>s.RowVersion).OriginalValue);
        Assert.NotEqual(EntityState.Deleted,context.Entry(schedule).State);
    }
}
