using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Repositories;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Tests.IntegrationTests.Repositories;

[Collection("SqlServer")]
public sealed class ScheduleAppointmentRepositoryTests(SqlServerFixture fixture) : RepositoryTestBase(fixture)
{
    private static readonly DateOnly WorkDate = new(2030, 1, 1);

    [SqlServerFact]
    public async Task ScheduleQueriesSupportDateRangeExistenceAndInactiveFilter()
    {
        var repository = new DoctorScheduleRepository(Db);
        Assert.Equal(Data.ScheduleId, (await repository.GetByDoctorAndDateAsync(Data.DoctorId, WorkDate))!.Id);
        Assert.True(await repository.ScheduleExistsAsync(Data.DoctorId, WorkDate));
        Assert.False(await repository.ScheduleExistsAsync(Data.DoctorId, WorkDate, Data.ScheduleId));
        Assert.Single((await repository.GetByDoctorIdAsync(Data.DoctorId, new PaginationParams())).Items);
        Assert.Single((await repository.GetByDateRangeAsync(Data.DoctorId, WorkDate, WorkDate, new PaginationParams())).Items);
        Assert.Empty((await repository.GetByDateRangeAsync(Data.DoctorId, WorkDate.AddDays(1), WorkDate.AddDays(2), new PaginationParams())).Items);
        (await Db.DoctorSchedules.FindAsync(Data.ScheduleId))!.IsActive = false;
        await Db.SaveChangesAsync();
        Assert.Empty((await repository.GetByDoctorIdAsync(Data.DoctorId, new PaginationParams())).Items);
        Assert.Single((await repository.GetByDoctorIdAsync(Data.DoctorId, new PaginationParams(), activeOnly: false)).Items);
    }

    [SqlServerTheory]
    [InlineData(AppointmentStatus.Pending, false)]
    [InlineData(AppointmentStatus.Confirmed, false)]
    [InlineData(AppointmentStatus.Completed, false)]
    [InlineData(AppointmentStatus.NoShow, false)]
    [InlineData(AppointmentStatus.Cancelled, true)]
    [InlineData(AppointmentStatus.Rejected, true)]
    [InlineData(AppointmentStatus.Rescheduled, true)]
    public async Task AvailableSlotsAndBookedQueriesAgreeWithDatabaseIndex(AppointmentStatus status, bool available)
    {
        (await Db.Appointments.FindAsync(Data.AppointmentId))!.Status = status;
        await Db.SaveChangesAsync();
        var slots = new TimeSlotRepository(Db);
        Assert.Equal(available, (await slots.GetAvailableSlotsAsync(Data.DoctorId, WorkDate)).Any(x => x.Id == Data.SlotId));
        Assert.Equal(!available, await new AppointmentRepository(Db).IsTimeSlotBookedAsync(Data.SlotId));
        Assert.True(await slots.HasAppointmentsAsync(Data.SlotId)); // Bao gồm lịch sử đã hủy.
        Assert.Equal(Data.ScheduleId, (await slots.GetWithScheduleAsync(Data.SlotId))!.DoctorSchedule.Id);
        Assert.Single(await slots.GetByScheduleIdAsync(Data.ScheduleId));
    }

    [SqlServerTheory]
    [InlineData("blocked")]
    [InlineData("schedule-inactive")]
    [InlineData("doctor-inactive")]
    [InlineData("doctor-deleted")]
    [InlineData("user-inactive")]
    [InlineData("user-deleted")]
    public async Task PublicAvailabilityExcludesIneligibleSlots(string reason)
    {
        switch (reason)
        {
            case "blocked": (await Db.TimeSlots.FindAsync(Data.SlotId))!.IsBlocked = true; break;
            case "schedule-inactive": (await Db.DoctorSchedules.FindAsync(Data.ScheduleId))!.IsActive = false; break;
            case "doctor-inactive": (await Db.Doctors.FindAsync(Data.DoctorId))!.IsActive = false; break;
            case "doctor-deleted": (await Db.Doctors.FindAsync(Data.DoctorId))!.IsDeleted = true; break;
            case "user-inactive": (await Db.Users.FindAsync(Data.UserId))!.IsActive = false; break;
            default: (await Db.Users.FindAsync(Data.UserId))!.IsDeleted = true; break;
        }
        await Db.SaveChangesAsync();
        Assert.Empty(await new TimeSlotRepository(Db).GetAvailableSlotsAsync(Data.DoctorId, WorkDate));
    }

    [SqlServerTheory]
    [InlineData(8, 30, 9, 0, false)]
    [InlineData(9, 30, 10, 0, false)]
    [InlineData(9, 15, 9, 45, true)]
    [InlineData(8, 30, 9, 15, true)]
    [InlineData(9, 0, 9, 30, true)]
    public async Task OverlapUsesHalfOpenIntervals(int startHour, int startMinute, int endHour, int endMinute, bool overlaps)
    {
        var repository = new AppointmentRepository(Db);
        (await Db.Appointments.FindAsync(Data.AppointmentId))!.Status = AppointmentStatus.Confirmed;
        await Db.SaveChangesAsync();
        var start = new TimeOnly(startHour, startMinute);
        var end = new TimeOnly(endHour, endMinute);
        Assert.Equal(overlaps, await repository.HasOverlappingAppointmentAsync(Data.PatientId, WorkDate, start, end));
        Assert.False(await repository.HasOverlappingAppointmentAsync(Data.PatientId, WorkDate, start, end, Data.AppointmentId));
        Assert.False(await repository.HasOverlappingAppointmentAsync(Data.PatientId, WorkDate.AddDays(1), start, end));
        Assert.False(await repository.HasOverlappingAppointmentAsync(int.MaxValue, WorkDate, start, end));
    }

    [SqlServerFact]
    public async Task HistoricalAppointmentQueriesSurviveDeletedPrincipalsAndFilterWorkDate()
    {
        var repository = new AppointmentRepository(Db);
        var appointment = (await Db.Appointments.FindAsync(Data.AppointmentId))!;
        (await Db.Doctors.FindAsync(Data.DoctorId))!.IsDeleted = true;
        (await Db.Specialties.FindAsync(Data.SpecialtyId))!.IsDeleted = true;
        (await Db.Users.FindAsync(Data.UserId))!.IsDeleted = true;
        await Db.SaveChangesAsync();
        Assert.Equal(appointment.Id, (await repository.GetByCodeAsync(appointment.AppointmentCode))!.Id);
        Assert.Single((await repository.GetByPatientIdAsync(Data.PatientId, new PaginationParams())).Items);
        Assert.Single((await repository.GetByDoctorIdAsync(Data.DoctorId, new PaginationParams())).Items);
        Assert.Single((await repository.GetByTimeSlotIdAsync(Data.SlotId, new PaginationParams())).Items);
        foreach (var sort in Enum.GetValues<AppointmentSort>())
            Assert.Single((await repository.SearchAsync(new AppointmentQuery(new PaginationParams(), PatientId: Data.PatientId,
                SpecialtyId: Data.SpecialtyId, Status: AppointmentStatus.Cancelled, FromDate: WorkDate, ToDate: WorkDate, Sort: sort))).Items);
        Assert.Empty((await repository.SearchAsync(new AppointmentQuery(new PaginationParams(), PatientId: Data.PatientId,
            FromDate: WorkDate.AddDays(1)))).Items);
    }

    [SqlServerFact]
    public async Task StatusHistorySupportsAppendAndStableChangedAtIdOrderOnly()
    {
        var repository = new AppointmentStatusHistoryRepository(Db);
        var changedAt = DateTime.UtcNow;
        await repository.AddRangeAsync([
            new AppointmentStatusHistory { AppointmentId = Data.AppointmentId, NewStatus = AppointmentStatus.Pending, ChangedAt = changedAt },
            new AppointmentStatusHistory { AppointmentId = Data.AppointmentId, OldStatus = AppointmentStatus.Pending, NewStatus = AppointmentStatus.Cancelled, ChangedAt = changedAt }
        ]);
        Assert.Empty((await repository.GetByAppointmentIdAsync(Data.AppointmentId, new PaginationParams())).Items);
        await Db.SaveChangesAsync();
        var result = await repository.GetByAppointmentIdAsync(Data.AppointmentId, new PaginationParams());
        Assert.Equal(2, result.TotalCount);
        Assert.True(result.Items[0].Id < result.Items[1].Id);
        Assert.DoesNotContain(repository.GetType().GetMethods(), method => method.Name is "Update" or "Remove");
    }
}
