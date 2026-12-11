using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Auditing;
// Values not explicitly listed here never enter a snapshot, including unknown future properties.
public static class AuditFieldPolicy
{
    public static readonly IReadOnlyDictionary<string,Type> Models=new Dictionary<string,Type>(StringComparer.Ordinal){
        [nameof(User)]=typeof(User),[nameof(UserRole)]=typeof(UserRole),[nameof(Doctor)]=typeof(Doctor),[nameof(Patient)]=typeof(Patient),
        [nameof(Specialty)]=typeof(Specialty),[nameof(DoctorSpecialty)]=typeof(DoctorSpecialty),[nameof(DoctorSchedule)]=typeof(DoctorSchedule),
        [nameof(TimeSlot)]=typeof(TimeSlot),[nameof(Appointment)]=typeof(Appointment),[nameof(Review)]=typeof(Review),[nameof(Notification)]=typeof(Notification),
        [nameof(Conversation)]=typeof(Conversation)};
    public static readonly IReadOnlyDictionary<string,string[]> Fields=new Dictionary<string,string[]>(StringComparer.Ordinal){
        [nameof(User)]=["IsActive","IsDeleted","LockoutEnd"],[nameof(UserRole)]=["UserId","RoleId"],
        [nameof(Doctor)]=["UserId","IsActive","IsDeleted","ExperienceYears","ConsultationFee"],[nameof(Patient)]=["UserId","IsActive"],
        [nameof(Specialty)]=["Name","Slug","IsActive","IsDeleted"],[nameof(DoctorSpecialty)]=["DoctorId","SpecialtyId","IsPrimary","IsActive"],
        [nameof(DoctorSchedule)]=["DoctorId","WorkDate","IsActive"],[nameof(TimeSlot)]=["DoctorScheduleId","StartTime","EndTime","IsBlocked"],
        [nameof(Appointment)]=["Status","TimeSlotId","ConsultationFee","RescheduledFromId"],
        [nameof(Review)]=["AppointmentId","Rating","ModerationStatus","IsDeleted"],
        [nameof(Notification)]=["Type","AppointmentId"],[nameof(Conversation)]=["AppointmentId","Type","IsActive"]};
    public static readonly IReadOnlyDictionary<string,string[]> Markers=new Dictionary<string,string[]>(StringComparer.Ordinal){
        [nameof(User)]=["FullName","Email","PhoneNumber","AvatarUrl"],[nameof(Doctor)]=["FullName","Biography","Qualification","ClinicAddress"],
        [nameof(Patient)]=["FullName","PhoneNumber","DateOfBirth","Gender","Address","EmergencyContactName","EmergencyContactPhone"],
        [nameof(Specialty)]=["Description","ImageUrl"],[nameof(DoctorSchedule)]=["Note"],[nameof(TimeSlot)]=["BlockReason"],
        [nameof(Review)]=["Comment","DoctorReply","ModerationReason"]};
    public static string[] For(string name)=>Fields.GetValueOrDefault(name)??[];
    public static string[] NamesOnly(string name)=>Markers.GetValueOrDefault(name)??[];
}
