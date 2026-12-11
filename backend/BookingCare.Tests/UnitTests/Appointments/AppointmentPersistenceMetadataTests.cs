using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using BookingCare.Tests.UnitTests.Schedules;
namespace BookingCare.Tests.UnitTests.Appointments;
public sealed class AppointmentPersistenceMetadataTests
{
    [Fact] public void Client_token_is_used_as_original_value_without_opening_sql()
    {
        using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost;Database=MetadataOnly;Integrated Security=True;TrustServerCertificate=True;").Options);
        var current=new byte[]{0,0,0,0,0,0,0,2};var a=new Appointment{Id=1,RowVersion=current};
        db.Attach(a);new AppointmentRepository(db).ExpectVersion(a,ScheduleHarness.Version);
        Assert.Equal(ScheduleHarness.Version,db.Entry(a).Property(x=>x.RowVersion).OriginalValue);
        Assert.Equal(current,db.Entry(a).Property(x=>x.RowVersion).CurrentValue);
        var index=db.Model.FindEntityType(typeof(Appointment))!.GetIndexes().Single(x=>x.GetDatabaseName()=="IX_Appointments_TimeSlotId");
        Assert.True(index.IsUnique);Assert.Equal("[Status] IN (0, 1, 2, 5)",index.GetFilter());
    }
}
