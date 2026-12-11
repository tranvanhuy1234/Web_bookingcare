namespace BookingCare.Application.Constants;
public static class AuditActions
{
    public const string Registered="Authentication.Registered",LoginSucceeded="Authentication.LoginSucceeded",LoginFailed="Authentication.LoginFailed",
        Logout="Authentication.Logout",LogoutAll="Authentication.LogoutAll",RefreshSucceeded="Authentication.RefreshSucceeded",RefreshFailed="Authentication.RefreshFailed",
        PasswordChanged="Authentication.PasswordChanged",PasswordResetRequested="Authentication.PasswordResetRequested",PasswordResetCompleted="Authentication.PasswordResetCompleted",
        SessionRevoked="Authentication.SessionRevoked",Created="Entity.Created",Updated="Entity.Updated",Deleted="Entity.Deleted",SoftDeleted="Entity.SoftDeleted",
        Restored="Entity.Restored",Activated="Entity.Activated",Deactivated="Entity.Deactivated",Locked="User.Locked",Unlocked="User.Unlocked",
        RoleAssigned="User.RoleAssigned",RoleRemoved="User.RoleRemoved",AppointmentCreated="Appointment.Created",StatusChanged="Appointment.StatusChanged",
        Cancelled="Appointment.Cancelled",Rescheduled="Appointment.Rescheduled",Approved="Review.Approved",Rejected="Review.Rejected",Hidden="Review.Hidden",Published="Review.Published",
        AccessDenied="Security.AccessDenied",TokenReplay="Security.TokenReplayDetected",AccountLockout="Security.AccountLockout",BusinessRejected="Security.BusinessOperationRejected";
    public static readonly IReadOnlySet<string> All=typeof(AuditActions).GetFields(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static)
        .Where(f=>f.IsLiteral&&f.FieldType==typeof(string)).Select(f=>(string)f.GetRawConstantValue()!).ToHashSet(StringComparer.Ordinal);
}
public static class AuditEntityNames
{
    public const string User="User",UserRole="UserRole",Doctor="Doctor",Patient="Patient",Specialty="Specialty",DoctorSpecialty="DoctorSpecialty",
        DoctorSchedule="DoctorSchedule",TimeSlot="TimeSlot",Appointment="Appointment",Review="Review",Notification="Notification",Conversation="Conversation",
        ConversationMember="ConversationMember",Authentication="Authentication",Security="Security";
}
