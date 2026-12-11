using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Services.Users;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Appointments;
public sealed class AppointmentAccess(IUserRepository users, IPatientRepository patients, IDoctorRepository doctors,
    ISpecialtyRepository specialties, IDoctorScheduleRepository schedules, IAppointmentRepository appointments,
    IAuthSecurityStore security, UserManagementGuard guard,IUnitOfWork work,IAppointmentPersistenceErrors errors)
{
    public int CurrentId=>guard.CurrentId;
    public async Task<int?> ScopeAsync(AppointmentActor actor,CancellationToken ct)
    {
        var u=await guard.CurrentAsync(ct);
        if(!u.UserRoles.Any(r=>r.Role.Name==actor.ToString()))throw new ForbiddenException();
        if(actor==AppointmentActor.Admin)return null;
        if(actor==AppointmentActor.Patient)
            return (await patients.GetByUserIdAsync(u.Id,true,cancellationToken:ct)??throw new ForbiddenException("Không có hồ sơ bệnh nhân.")).Id;
        return (await doctors.GetByUserIdAsync(u.Id,true,cancellationToken:ct)??throw new ForbiddenException("Không có hồ sơ bác sĩ.")).Id;
    }
    public async Task<Appointment> OwnedAsync(AppointmentActor actor,int id,bool tracking,CancellationToken ct)
    {
        var scope=await ScopeAsync(actor,ct);
        var a=await appointments.GetWorkflowAsync(id,tracking,ct)??throw Missing();
        if(actor==AppointmentActor.Patient&&a.PatientId!=scope || actor==AppointmentActor.Doctor&&a.DoctorId!=scope)throw Missing();
        return a;
    }
    public static NotFoundException Missing()=>new("Không tìm thấy lịch hẹn.","APPOINTMENT_NOT_FOUND");
    public async Task<T> MutateAsync<T>(AppointmentActor actor,int patientId,int doctorId,int specialtyId,int? appointmentId,
        IReadOnlyList<int> scheduleIds,Func<Task<T>> action,CancellationToken ct)
    {
        try
        {
            await work.BeginTransactionAsync(cancellationToken:ct);
            await users.LockAdministrationAsync(ct);
            await doctors.LockAsync(doctorId,ct);
            await patients.LockAsync(patientId,ct);
            var links=await doctors.GetLinksAsync(doctorId,ct:ct);
            foreach(var id in links.Where(l=>l.IsActive&&l.IsPrimary).Select(l=>l.SpecialtyId).Append(specialtyId).Distinct().Order())await specialties.LockAsync(id,ct);
            foreach(var id in scheduleIds.Distinct().Order())await schedules.LockAsync(id,ct);
            if(appointmentId.HasValue)await appointments.LockAsync(appointmentId.Value,ct);
            var p=await patients.GetBookingProfileAsync(patientId,ct)??throw new ConflictException("Không có hồ sơ bệnh nhân.","PATIENT_NOT_ELIGIBLE");
            var d=await doctors.GetManagementAsync(doctorId,ct:ct)??throw new ConflictException("Không tìm thấy bác sĩ.","DOCTOR_NOT_ELIGIBLE");
            foreach(var id in new[]{CurrentId,p.UserId,d.UserId}.Distinct().Order())await security.LockUserAsync(id,ct);
            await ScopeAsync(actor,ct);
            var result=await action();
            await work.SaveChangesAsync(ct);
            await work.CommitTransactionAsync(ct);
            return result;
        }
        catch(Exception error)
        {
            // Preserve original exception even if cleanup also fails. UoW itself invalidates failed scopes.
            if(work.HasActiveTransaction) { try {await work.RollbackTransactionAsync(CancellationToken.None);} catch { } }
            var code=errors.ConflictCode(error);
            if(code is not null)throw new ConflictException(code=="RESOURCE_BUSY"?"Tài nguyên đang được xử lý. Kiểm tra lại dữ liệu trước khi thử lại.":"Dữ liệu đã thay đổi hoặc xung đột. Vui lòng tải lại.",code);
            throw;
        }
    }
}
