namespace BookingCare.Application.Options;
public sealed class AppointmentOptions
{
    public int PatientCancellationDeadlineHours { get; set; } = 2;
    public int PatientRescheduleDeadlineHours { get; set; } = 2;
    public string AppointmentCodePrefix { get; set; } = "BC";
    public bool IsValid() => PatientCancellationDeadlineHours is >= 0 and <= 168 && PatientRescheduleDeadlineHours is >= 0 and <= 168 &&
        !string.IsNullOrEmpty(AppointmentCodePrefix) && System.Text.RegularExpressions.Regex.IsMatch(AppointmentCodePrefix, "^[A-Z0-9]{1,12}$");
}
