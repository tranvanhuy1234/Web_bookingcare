using BookingCare.Application.Common.Pagination;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Repositories;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Tests.IntegrationTests.Repositories;

[Collection("SqlServer")]
public sealed class NotificationReviewStatisticsTests(SqlServerFixture fixture) : RepositoryTestBase(fixture)
{
    [SqlServerFact]
    public async Task NotificationsSeparateVisibleDueAndPendingEmailsAndRespectLimits()
    {
        var now = DateTime.UtcNow.AddHours(1);
        Notification New(DateTime? published, DateTime? scheduled = null, EmailDeliveryStatus status = EmailDeliveryStatus.Pending, int retry = 0) => new()
        {
            UserId = Data.UserId, Title = "Synthetic", Content = "Synthetic", PublishedAt = published,
            ScheduledAt = scheduled, EmailStatus = status, RetryCount = retry
        };
        var visible = New(now.AddMinutes(-1));
        visible.DeduplicationKey = Guid.NewGuid().ToString("N");
        var read = New(now.AddMinutes(-1), status: EmailDeliveryStatus.Sent);
        read.IsRead = true;
        var due = New(null, now.AddMinutes(-1));
        Db.Notifications.AddRange(visible, read, due,
            New(null, now.AddDays(1)), New(now.AddDays(1)),
            New(now.AddMinutes(-1), status: EmailDeliveryStatus.Failed, retry: 3));
        await Db.SaveChangesAsync();
        var repository = new NotificationRepository(Db);
        Assert.Equal(3, (await repository.GetByUserIdAsync(Data.UserId, now, new PaginationParams())).TotalCount);
        Assert.Equal(2, await repository.CountUnreadAsync(Data.UserId, now));
        Assert.Equal(2, (await repository.GetUnreadAsync(Data.UserId, now, new PaginationParams())).TotalCount);
        Assert.Single((await repository.GetByUserIdAsync(Data.UserId, now, new PaginationParams(), true)).Items);
        Assert.Equal(due.Id, Assert.Single(await repository.GetDueNotificationsAsync(now), x => x.UserId == Data.UserId).Id);
        Assert.Equal(visible.Id, Assert.Single(await repository.GetPendingEmailsAsync(now), x => x.UserId == Data.UserId).Id);
        Assert.Equal(visible.Id, (await repository.GetByDeduplicationKeyAsync(visible.DeduplicationKey))!.Id);
        Assert.Single(await repository.GetPendingEmailsAsync(now, limit: 1));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => repository.GetDueNotificationsAsync(now, limit: 101));
    }

    [SqlServerFact]
    public async Task RatingsAggregateOnlyPublishedNonDeletedReviewsAtSqlServer()
    {
        var repository = new ReviewRepository(Db);
        var existing = await Db.Reviews.SingleAsync(x => x.AppointmentId == Data.AppointmentId);
        existing.ModerationStatus = ReviewModerationStatus.Published;
        foreach (var (rating, status, deleted) in new[] {
            (1, ReviewModerationStatus.Published, false),
            (3, ReviewModerationStatus.Pending, false),
            (1, ReviewModerationStatus.Published, true) })
        {
            var appointment = Data.NewAppointment(AppointmentStatus.Cancelled);
            Db.Add(appointment);
            await Db.SaveChangesAsync();
            Db.Reviews.Add(new Review { AppointmentId = appointment.Id, Rating = rating, ModerationStatus = status, IsDeleted = deleted });
        }
        await Db.SaveChangesAsync();
        Assert.Equal(3d, await repository.GetAverageRatingAsync(Data.DoctorId));
        Assert.Equal(2, await repository.CountByDoctorIdAsync(Data.DoctorId));
        Assert.Equal(2, (await repository.GetPublishedReviewsAsync(Data.DoctorId, new PaginationParams())).TotalCount);
        Assert.Equal(3, (await repository.GetByDoctorIdAsync(Data.DoctorId, new PaginationParams())).TotalCount);
        Assert.Equal(4, (await repository.GetByDoctorIdAsync(Data.DoctorId, new PaginationParams(), includeDeleted: true)).TotalCount);
        Assert.Equal(existing.Id, (await repository.GetByAppointmentIdAsync(Data.AppointmentId))!.Id);
        existing.IsDeleted = true;
        await Db.SaveChangesAsync();
        Assert.Null(await repository.GetByAppointmentIdAsync(Data.AppointmentId));
        Assert.NotNull(await repository.GetByAppointmentIdAsync(Data.AppointmentId, includeDeleted: true));
        Assert.Null(await repository.GetAverageRatingAsync(int.MaxValue));
        Assert.Equal(0, await repository.CountByDoctorIdAsync(int.MaxValue));
    }

    [SqlServerFact]
    public async Task StatisticsGroupByActualWorkDateStatusAndSpecialty()
    {
        var repository = new StatisticsRepository(Db);
        var workDate = new DateOnly(2040, 2, 3);
        (await Db.DoctorSchedules.FindAsync(Data.ScheduleId))!.WorkDate = workDate;
        await Db.SaveChangesAsync();
        Assert.Equal(1, await repository.CountAppointmentsAsync(workDate, workDate));
        var status = Assert.Single(await repository.GetAppointmentsByStatusAsync(workDate, workDate));
        Assert.Equal(AppointmentStatus.Cancelled, status.Status);
        Assert.Equal(1, status.Count);
        Assert.Equal(workDate, Assert.Single(await repository.GetAppointmentsByPeriodAsync(workDate, workDate)).WorkDate);
        Assert.Equal(Data.SpecialtyId, Assert.Single(await repository.GetAppointmentsBySpecialtyAsync(workDate, workDate)).SpecialtyId);
        Assert.Empty(await repository.GetAppointmentsByPeriodAsync(workDate.AddDays(1), workDate.AddDays(1)));
        var doctorsBefore = await repository.CountDoctorsAsync();
        var patientsBefore = await repository.CountPatientsAsync();
        Assert.True(doctorsBefore > 0);
        Assert.True(patientsBefore > 0);
        (await Db.Doctors.FindAsync(Data.DoctorId))!.IsDeleted = true;
        var patient = (await Db.Patients.Include(x => x.User).SingleAsync(x => x.Id == Data.PatientId));
        patient.User.IsDeleted = true;
        await Db.SaveChangesAsync();
        Assert.Equal(doctorsBefore - 1, await repository.CountDoctorsAsync());
        Assert.Equal(patientsBefore - 1, await repository.CountPatientsAsync());
        Assert.Equal(1, await repository.CountAppointmentsAsync(workDate, workDate)); // Không mất lịch sử.
    }
}
