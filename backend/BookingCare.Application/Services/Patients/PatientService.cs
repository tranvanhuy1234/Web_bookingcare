using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Mappings;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Services.Profiles;
using BookingCare.Application.Validators.Profiles;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Patients;
public sealed class PatientService(IPatientRepository patients,IUnitOfWork work,ProfileWorkflow flow) : IPatientService
{
    private static NotFoundException Missing()=>new("Không tìm thấy bệnh nhân.","PATIENT_NOT_FOUND");
    public async Task<PagedResult<PatientProfileDto>> SearchAsync(PatientQuery q,CancellationToken ct=default)
    { await flow.AdminAsync(ct);ProfileValidator.PatientQuery(q);return await patients.SearchManagementAsync(q,ct); }
    public async Task<PatientProfileDto> GetAsync(int id,CancellationToken ct=default)
    { await flow.AdminAsync(ct);return await patients.GetProfileAsync(id,ct)??throw Missing(); }
    public Task<ProfileCreatedResponse> CreateAsync(CreatePatientRequest request,CancellationToken ct=default)=>CreateCoreAsync(null,request.Account,request.Profile,ct);
    public Task<ProfileCreatedResponse> FromUserAsync(int userId,UpdatePatientRequest request,CancellationToken ct=default)=>CreateCoreAsync(userId,null,request,ct);
    private async Task<ProfileCreatedResponse> CreateCoreAsync(int? userId,AccountProfileRequest? account,UpdatePatientRequest request,CancellationToken ct)
    {
        ProfileValidator.Patient(request);
        try
        {
            await flow.BeginAdminAsync(ct);await flow.LockUsersAsync(userId,ct);
            var user=userId.HasValue?await flow.UserAsync(userId.Value,ct):await flow.NewUserAsync(account!,ct);
            if(userId.HasValue && await patients.GetByUserIdAsync(user.Id,true,cancellationToken:ct) is not null)throw new ConflictException("User đã có Patient Profile.","PATIENT_PROFILE_EXISTS");
            var added=await flow.AddRoleAsync(user,"Patient",ct);
            var p=new Patient{User=user,IsActive=user.IsActive};ProfileMappings.Apply(p,request);
            await patients.AddAsync(p,ct);await flow.FinishAsync(ct);return new(p.Id,user.Id,added);
        }
        catch { await flow.AbortAsync();throw; }
    }
    private async Task<Patient> LockedAsync(int id,CancellationToken ct)
    {
        await patients.LockAsync(id,ct);var hint=await patients.GetManagementAsync(id,ct:ct)??throw Missing();
        await flow.LockUsersAsync(hint.UserId,ct);
        return (await patients.GetManagementAsync(id,true,ct))!;
    }
    public async Task UpdateAsync(int id,UpdatePatientRequest request,CancellationToken ct=default)
    {
        ProfileValidator.Patient(request);
        try { await flow.BeginAdminAsync(ct);var p=await LockedAsync(id,ct);await flow.UserAsync(p.UserId,ct);ProfileMappings.Apply(p,request);await flow.FinishAsync(ct); }
        catch { await flow.AbortAsync();throw; }
    }
    public async Task ChangeStateAsync(int id,bool active,CancellationToken ct=default)
    {
        try
        {
            await flow.BeginAdminAsync(ct);var p=await LockedAsync(id,ct);
            if(active)
            {
                var user=await flow.UserAsync(p.UserId,ct);
                if(!user.IsActive || !user.UserRoles.Any(r=>r.Role.Name=="Patient"))throw new ConflictException("User phải hoạt động và có Role Patient.","PATIENT_USER_INELIGIBLE");
            }
            else if(await patients.HasPendingAppointmentsAsync(id,ct))throw new ConflictException("Bệnh nhân còn lịch hẹn chưa xử lý.","PATIENT_HAS_PENDING_APPOINTMENTS");
            p.IsActive=active;await flow.FinishAsync(ct);
        }
        catch { await flow.AbortAsync();throw; }
    }
    public async Task<PatientProfileDto> MeAsync(CancellationToken ct=default)
    {
        await flow.RequireRoleAsync("Patient",ct);
        var p=await patients.GetByUserIdAsync(flow.CurrentId,cancellationToken:ct)??throw Missing();
        if(!p.IsActive)throw new ForbiddenException("Hồ sơ bệnh nhân chưa hoạt động.","PROFILE_INACTIVE");
        return (await patients.GetProfileAsync(p.Id,ct))!;
    }
    public async Task UpdateMeAsync(UpdatePatientRequest request,CancellationToken ct=default)
    {
        ProfileValidator.Patient(request);var self=await MeAsync(ct);
        try
        {
            await work.BeginTransactionAsync(cancellationToken:ct);await patients.LockAsync(self.Id,ct);await flow.LockSelfAsync(ct);
            await flow.RequireRoleAsync("Patient",ct);
            var p=await patients.GetManagementAsync(self.Id,true,ct)??throw Missing();
            if(!p.IsActive)throw new ForbiddenException();
            ProfileMappings.Apply(p,request);await flow.FinishAsync(ct);
        }
        catch { await flow.AbortAsync();throw; }
    }
}

