using BookingCare.Application.DTOs.Schedules;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Options;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Common;

public sealed class ScheduleClock(TimeProvider provider, ScheduleOptions options)
{
    public (DateOnly Date, TimeOnly Time) Now
    {
        get { var local = TimeZoneInfo.ConvertTime(provider.GetUtcNow(), options.Zone); return (DateOnly.FromDateTime(local.DateTime), TimeOnly.FromDateTime(local.DateTime)); }
    }
    public DateTime ToUtc(DateOnly date, TimeOnly time) => TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(time, DateTimeKind.Unspecified), options.Zone);
    public bool IsFuture(DateOnly date, TimeOnly start) { var now = Now; return date > now.Date || date == now.Date && start > now.Time; }
    public void WorkDate(DateOnly date)
    {
        var today = Now.Date;
        if (date < today || date > today.AddDays(options.MaxScheduleDaysAhead))
            throw new ValidationException("Ngày làm việc phải từ hôm nay đến tối đa " + options.MaxScheduleDaysAhead + " ngày tới.", "INVALID_WORK_DATE");
    }
}
public static class ScheduleRules
{
    public static readonly AppointmentStatus[] Occupying =
        [AppointmentStatus.Pending, AppointmentStatus.Confirmed, AppointmentStatus.Completed, AppointmentStatus.NoShow];
    public static bool Occupies(AppointmentStatus status) => Occupying.Contains(status);
    public static string Status(bool booked, bool expired, bool blocked, bool eligible) =>
        booked ? "Booked" : expired ? "Expired" : blocked ? "Blocked" : !eligible ? "Unavailable" : "Available";
    public static byte[] Version(string? value)
    {
        try { var result = Convert.FromBase64String(value ?? ""); if (result.Length == 8) return result; }
        catch (FormatException) { }
        throw new ValidationException("RowVersion phải là Base64 của 8 byte.", "INVALID_ROW_VERSION");
    }
    public static void Match(byte[] actual, string? expected)
    {
        if (!actual.SequenceEqual(Version(expected))) throw new ConflictException("Dữ liệu đã thay đổi. Vui lòng tải lại.", "CONCURRENCY_CONFLICT");
    }
    public static void Note(string? value)
    { if (value?.Length > 500) throw new ValidationException("Ghi chú tối đa 500 ký tự."); }
    public static string Reason(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 255) throw new ValidationException("Lý do khóa bắt buộc, tối đa 255 ký tự.");
        return value.Trim();
    }
    public static void Slots(SlotVersionRequest[]? slots)
    {
        if (slots is null || slots.Length is < 1 or > 32 || slots.Any(s => s is null || s.SlotId < 1) || slots.Select(s => s.SlotId).Distinct().Count() != slots.Length)
            throw new ValidationException("Chọn 1–32 khung giờ khác nhau.");
        foreach (var s in slots) Version(s.RowVersion);
    }
}
