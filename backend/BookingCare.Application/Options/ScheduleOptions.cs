namespace BookingCare.Application.Options;

public sealed class ScheduleOptions
{
    public TimeOnly EarliestWorkingTime { get; set; } = new(6, 0);
    public TimeOnly LatestWorkingTime { get; set; } = new(22, 0);
    public int MaxScheduleDaysAhead { get; set; } = 90;
    public int MaxBatchDays { get; set; } = 31;
    public string ClinicTimeZone { get; set; } = "Asia/Ho_Chi_Minh";
    public TimeZoneInfo Zone => TimeZoneInfo.FindSystemTimeZoneById(ClinicTimeZone);
    public bool IsValid()
    {
        if (string.IsNullOrWhiteSpace(ClinicTimeZone)) return false;
        try
        {
            _ = Zone;
            return EarliestWorkingTime < LatestWorkingTime &&
                EarliestWorkingTime.Ticks % TimeSpan.TicksPerMinute == 0 && LatestWorkingTime.Ticks % TimeSpan.TicksPerMinute == 0 &&
                EarliestWorkingTime.Minute % 30 == 0 && LatestWorkingTime.Minute % 30 == 0 &&
                MaxScheduleDaysAhead is >= 1 and <= 90 && MaxBatchDays is >= 1 and <= 31;
        }
        catch (TimeZoneNotFoundException) { return false; }
        catch (InvalidTimeZoneException) { return false; }
    }
}
