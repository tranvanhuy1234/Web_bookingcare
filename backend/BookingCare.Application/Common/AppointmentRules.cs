using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Options;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Common;
public static class AppointmentRules
{
    public static void Fee(decimal value)
    { if (value < 0 || value > 9999999999999999.99m || decimal.Round(value,2) != value) throw new ValidationException("Giá khám không hợp lệ."); }
    public static string? Reason(string? reason, bool required = false, int max = 1000)
    {
        if (reason?.Length > max || required && string.IsNullOrWhiteSpace(reason)) throw new ValidationException("Lý do " + (required ? "bắt buộc, " : "") + "tối đa " + max + " ký tự.");
        return string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
    }
    public static void Patient(BookingPatient? patient, DateOnly today)
    {
        if (patient is null || !patient.IsActive || !patient.UserIsActive || patient.UserIsDeleted || !patient.HasPatientRole)
            throw new ConflictException("Hồ sơ bệnh nhân không đủ điều kiện.", "PATIENT_NOT_ELIGIBLE");
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(patient.FullName) || patient.FullName.Trim().Length > 100) missing.Add("FullName");
        if (string.IsNullOrWhiteSpace(patient.PhoneNumber) || !System.Text.RegularExpressions.Regex.IsMatch(patient.PhoneNumber, @"^\+?[0-9]{9,15}$")) missing.Add("PhoneNumber");
        if (patient.DateOfBirth is null || patient.DateOfBirth > today) missing.Add("DateOfBirth");
        if (patient.Gender is null || !Enum.IsDefined(patient.Gender.Value)) missing.Add("Gender");
        if (missing.Count > 0) throw new AppointmentConflictException("Vui lòng hoàn thiện hồ sơ bệnh nhân: " + string.Join(", ",missing), "PATIENT_PROFILE_INCOMPLETE",
            new Dictionary<string,object> { ["missingFields"] = missing });
    }
    public static bool CanCancel(AppointmentActor actor, AppointmentStatus state, DateTime now, DateTime start, AppointmentOptions options) =>
        state is AppointmentStatus.Pending or AppointmentStatus.Confirmed &&
        (actor == AppointmentActor.Patient ? now < start && start - now >= TimeSpan.FromHours(options.PatientCancellationDeadlineHours) :
            state == AppointmentStatus.Pending || now < start);
    public static bool CanReschedule(AppointmentActor actor, AppointmentStatus state, DateTime now, DateTime start, AppointmentOptions options) =>
        state == AppointmentStatus.Confirmed && actor != AppointmentActor.Doctor && now < start &&
        (actor == AppointmentActor.Admin || start - now >= TimeSpan.FromHours(options.PatientRescheduleDeadlineHours));
}
