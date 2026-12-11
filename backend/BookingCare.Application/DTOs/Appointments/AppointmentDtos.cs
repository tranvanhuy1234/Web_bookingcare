using System.Text.Json.Serialization;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.DTOs.Appointments;
public enum AppointmentActor { Patient, Doctor, Admin }
public sealed record CreateAppointmentRequest(int DoctorId, int SpecialtyId, int TimeSlotId, string? Reason, [property: JsonRequired] decimal ExpectedConsultationFee);
public sealed record AppointmentVersionRequest(string RowVersion);
public sealed record RejectAppointmentRequest(string Reason, string RowVersion);
public sealed record CancelAppointmentRequest(string CancellationReason, string RowVersion);
public sealed record RescheduleAppointmentRequest(int NewTimeSlotId, string Reason, [property: JsonRequired] decimal ExpectedConsultationFee, string RowVersion);
public sealed record AppointmentHistoryDto(long Id, AppointmentStatus? OldStatus, AppointmentStatus NewStatus, DateTime ChangedAt, string? ChangedBy, string? Note);
public sealed record AppointmentPatientDto(int Id, string Name, string? PhoneNumber, DateOnly? DateOfBirth, Gender? Gender);
public sealed record AppointmentDto
{
    public int Id { get; init; }
    public string AppointmentCode { get; init; } = "";
    public int DoctorId { get; init; }
    public string DoctorName { get; init; } = "";
    public string? DoctorAvatarUrl { get; init; }
    public int SpecialtyId { get; init; }
    public string SpecialtyName { get; init; } = "";
    public int TimeSlotId { get; init; }
    public DateOnly WorkDate { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public AppointmentStatus Status { get; init; }
    public decimal ConsultationFee { get; init; }
    public string? Reason { get; init; }
    public string? CancellationReason { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public DateTime? ConfirmedAt { get; init; }
    public DateTime? CancelledAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public int? RescheduledFromId { get; init; }
    public int? RescheduledToId { get; init; }
    public string RowVersion { get; init; } = "";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AppointmentPatientDto? Patient { get; init; }
    public bool CanCancel { get; init; }
    public bool CanReschedule { get; init; }
    public bool CanConfirm { get; init; }
    public bool CanReject { get; init; }
    public bool CanComplete { get; init; }
    public bool CanMarkNoShow { get; init; }
}
// Infrastructure projects only these scalar fields; no User entity/password/token materialization.
public sealed record AppointmentSnapshot
{
    public int Id { get; init; }
    public int PatientId { get; init; }
    public int DoctorId { get; init; }
    public int SpecialtyId { get; init; }
    public int TimeSlotId { get; init; }
    public string AppointmentCode { get; init; } = "";
    public string DoctorName { get; init; } = "";
    public string? DoctorAvatarUrl { get; init; }
    public string SpecialtyName { get; init; } = "";
    public string? PatientName { get; init; }
    public string? PhoneNumber { get; init; }
    public DateOnly? DateOfBirth { get; init; }
    public Gender? Gender { get; init; }
    public DateOnly WorkDate { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public AppointmentStatus Status { get; init; }
    public decimal ConsultationFee { get; init; }
    public string? Reason { get; init; }
    public string? CancellationReason { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public DateTime? ConfirmedAt { get; init; }
    public DateTime? CancelledAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public int? RescheduledFromId { get; init; }
    public int? RescheduledToId { get; init; }
    public byte[] RowVersion { get; init; } = [];
}
public sealed record BookingPatient(int Id, int UserId, string FullName, string? PhoneNumber, DateOnly? DateOfBirth, Gender? Gender,
    bool IsActive, bool UserIsActive, bool UserIsDeleted, bool HasPatientRole);
public sealed record AppointmentRescheduleResultDto(AppointmentDto OldAppointment, AppointmentDto NewAppointment);
