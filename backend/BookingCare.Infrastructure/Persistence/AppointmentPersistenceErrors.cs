using BookingCare.Application.Interfaces.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Infrastructure.Persistence;
public sealed class AppointmentPersistenceErrors : IAppointmentPersistenceErrors
{
    public string? ConflictCode(Exception error)
    {
        if (error is DbUpdateConcurrencyException) return "CONCURRENCY_CONFLICT";
        var sql = Find(error);
        if (sql is { Number: 1205 or 1222 or 51000 }) return "RESOURCE_BUSY";
        if (sql is { Number: 547 }) return "APPOINTMENT_REFERENCE_CONFLICT";
        if (sql is not { Number: 2601 or 2627 }) return null;
        if (sql.Message.Contains("IX_Notifications_DeduplicationKey",StringComparison.Ordinal)) return "NOTIFICATION_DUPLICATE";
        if (sql.Message.Contains("IX_Appointments_AppointmentCode",StringComparison.Ordinal)) return "APPOINTMENT_CODE_CONFLICT";
        if (sql.Message.Contains("IX_Appointments_TimeSlotId",StringComparison.Ordinal)) return "TIME_SLOT_NOT_AVAILABLE";
        if (sql.Message.Contains("IX_Appointments_RescheduledFromId",StringComparison.Ordinal)) return "APPOINTMENT_ALREADY_RESCHEDULED";
        return null;
    }
    private static SqlException? Find(Exception? error) => error is null ? null : error as SqlException ?? Find(error.InnerException);
}
