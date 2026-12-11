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
namespace BookingCare.Application.Services.Doctors;
public sealed class DoctorService(IDoctorRepository doctors,ISpecialtyRepository specialties,IUnitOfWork work,ProfileWorkflow flow) : IDoctorService
{
    private static NotFoundException Missing()=>new("Không tìm thấy bác sĩ.","DOCTOR_NOT_FOUND");
    private static void Editable(Doctor d) { if(d.IsDeleted)throw new ConflictException("Cần khôi phục hồ sơ trước.","DOCTOR_DELETED"); }
    private async Task LockSpecialtiesAsync(IEnumerable<int> ids,CancellationToken ct)
    { foreach(var id in ids.Distinct().Order())await specialties.LockAsync(id,ct); }
    private async Task ValidSpecialtyAsync(int id,CancellationToken ct)
    {
        var s=await specialties.GetForManagementAsync(id,ct:ct);
        if(s is null || !s.IsActive || s.IsDeleted)throw new ConflictException("Chuyên khoa không tồn tại hoặc chưa hoạt động.","SPECIALTY_UNAVAILABLE");
    }
    private async Task<Doctor> LockedAsync(int id,int? extra,CancellationToken ct)
    {
        await doctors.LockAsync(id,ct);
        var hint=await doctors.GetManagementAsync(id,ct:ct)??throw Missing();
        var links=await doctors.GetLinksAsync(id,ct:ct);
        await LockSpecialtiesAsync(links.Select(s=>s.SpecialtyId).Concat(extra.HasValue?[extra.Value]:[]),ct);
        await flow.LockUsersAsync(hint.UserId,ct);
        return (await doctors.GetManagementAsync(id,true,ct))!;
    }
    public Task<PagedResult<DoctorDto>> GetPublicAsync(DoctorQuery query,CancellationToken ct=default)
    { ProfileValidator.DoctorQuery(query);return doctors.SearchPublicAsync(query,ct); }
    public async Task<DoctorDto> GetPublicAsync(int id,CancellationToken ct=default)=>await doctors.GetPublicProfileAsync(id,ct)??throw Missing();
    public async Task<PagedResult<DoctorProfileDto>> GetAdminAsync(DoctorQuery query,CancellationToken ct=default)
    { await flow.AdminAsync(ct);ProfileValidator.DoctorQuery(query);return await doctors.SearchManagementAsync(query,ct); }
    public async Task<DoctorProfileDto> GetAdminAsync(int id,CancellationToken ct=default)
    { await flow.AdminAsync(ct);return await doctors.GetProfileAsync(id,ct)??throw Missing(); }
    public Task<ProfileCreatedResponse> CreateAsync(CreateDoctorRequest r,CancellationToken ct=default)=>CreateCoreAsync(null,r.Account,r.Profile,r.SpecialtyIds,r.PrimarySpecialtyId,ct);
    public Task<ProfileCreatedResponse> FromUserAsync(int userId,CreateDoctorFromUserRequest r,CancellationToken ct=default)=>CreateCoreAsync(userId,null,r.Profile,r.SpecialtyIds,r.PrimarySpecialtyId,ct);
    private async Task<ProfileCreatedResponse> CreateCoreAsync(int? userId,AccountProfileRequest? account,DoctorFields fields,int[] ids,int primary,CancellationToken ct)
    {
        ProfileValidator.Doctor(fields);ProfileValidator.Specialties(ids,primary);
        try
        {
            await flow.BeginAdminAsync(ct);
            await LockSpecialtiesAsync(ids,ct);
            await flow.LockUsersAsync(userId,ct);
            foreach(var id in ids)await ValidSpecialtyAsync(id,ct);
            var user=userId.HasValue?await flow.UserAsync(userId.Value,ct):await flow.NewUserAsync(account!,ct);
            if(userId.HasValue && await doctors.GetByUserIdAsync(user.Id,true,cancellationToken:ct) is not null)
                throw new ConflictException("User đã có hồ sơ bác sĩ; hồ sơ đã xóa phải Restore.","DOCTOR_PROFILE_EXISTS");
            var roleAdded=await flow.AddRoleAsync(user,"Doctor",ct);
            var doctor=new Doctor{User=user,IsActive=user.IsActive};
            ProfileMappings.Apply(doctor,fields);await doctors.AddAsync(doctor,ct);
            foreach(var id in ids)await doctors.AddSpecialtyAsync(new DoctorSpecialty{Doctor=doctor,SpecialtyId=id,IsActive=true,IsPrimary=id==primary,AssignedAt=DateTime.UtcNow},ct);
            await flow.FinishAsync(ct);
            return new(doctor.Id,user.Id,roleAdded);
        }
        catch { await flow.AbortAsync();throw; }
    }
    public async Task UpdateAsync(int id,DoctorFields request,CancellationToken ct=default)
    {
        ProfileValidator.Doctor(request);
        try { await flow.BeginAdminAsync(ct);var d=await LockedAsync(id,null,ct);Editable(d);ProfileMappings.Apply(d,request);await flow.FinishAsync(ct); }
        catch { await flow.AbortAsync();throw; }
    }
    private async Task ValidActivationAsync(Doctor d,CancellationToken ct)
    {
        var user=await flow.UserAsync(d.UserId,ct);
        if(!user.IsActive || !user.UserRoles.Any(r=>r.Role.Name=="Doctor"))throw new ConflictException("User phải hoạt động và có Role Doctor.","DOCTOR_USER_INELIGIBLE");
        var links=await doctors.GetLinksAsync(d.Id,ct:ct);
        var primary=links.SingleOrDefault(s=>s.IsActive && s.IsPrimary)??throw new ConflictException("Cần một chuyên khoa chính hợp lệ.","PRIMARY_SPECIALTY_REQUIRED");
        await ValidSpecialtyAsync(primary.SpecialtyId,ct);
    }
    private async Task CheckPendingAsync(int id,CancellationToken ct)
    {
        if(await doctors.HasPendingAppointmentsAsync(id,ct:ct))throw new ConflictException("Bác sĩ còn lịch hẹn chưa xử lý.","DOCTOR_HAS_PENDING_APPOINTMENTS");
        if(await doctors.HasFutureSchedulesAsync(id,DateOnly.FromDateTime(DateTime.UtcNow),ct))throw new ConflictException("Bác sĩ còn lịch làm việc đang hoạt động từ hôm nay.","DOCTOR_HAS_ACTIVE_SCHEDULES");
    }
    public async Task ChangeStateAsync(int id,string action,CancellationToken ct=default)
    {
        try
        {
            await flow.BeginAdminAsync(ct);var d=await LockedAsync(id,null,ct);
            if(action!="restore" && action!="delete")Editable(d);
            if(action=="activate") { await ValidActivationAsync(d,ct);d.IsActive=true; }
            else if(action is "deactivate" or "delete")
            {
                await CheckPendingAsync(id,ct);d.IsActive=false;
                if(action=="delete" && !d.IsDeleted){d.IsDeleted=true;d.DeletedAt=DateTime.UtcNow;}
            }
            else if(action=="restore" && d.IsDeleted)
            { await ValidActivationAsync(d,ct);d.IsDeleted=false;d.DeletedAt=null;d.IsActive=false; }
            await flow.FinishAsync(ct);
        }
        catch { await flow.AbortAsync();throw; }
    }
    public async Task<IReadOnlyList<DoctorSpecialtyDto>> SpecialtiesAsync(int id,CancellationToken ct=default)=>(await GetAdminAsync(id,ct)).Specialties;
    public async Task ChangeSpecialtyAsync(int id,int specialtyId,string action,CancellationToken ct=default)
    {
        if(specialtyId<=0)throw new ValidationException("Chuyên khoa không hợp lệ.");
        try
        {
            await flow.BeginAdminAsync(ct);var d=await LockedAsync(id,specialtyId,ct);Editable(d);
            var links=await doctors.GetLinksAsync(id,true,ct);var link=links.SingleOrDefault(s=>s.SpecialtyId==specialtyId);
            if(action=="assign")
            {
                await ValidSpecialtyAsync(specialtyId,ct);
                if(link?.IsActive==true)throw new ConflictException("Chuyên khoa đã được gán.","DOCTOR_SPECIALTY_EXISTS");
                if(link is null)await doctors.AddSpecialtyAsync(new DoctorSpecialty{DoctorId=id,SpecialtyId=specialtyId,IsActive=true,AssignedAt=DateTime.UtcNow},ct);
                else { link.IsActive=true;link.IsPrimary=false;link.AssignedAt=DateTime.UtcNow; }
            }
            else
            {
                if(link is null || !link.IsActive)throw new NotFoundException("Không có chuyên khoa đang được gán.","DOCTOR_SPECIALTY_NOT_FOUND");
                if(action=="remove")
                {
                    if(await doctors.HasPendingAppointmentsAsync(id,specialtyId,ct))throw new ConflictException("Chuyên khoa còn lịch hẹn chưa xử lý.","DOCTOR_SPECIALTY_HAS_APPOINTMENTS");
                    if(d.IsActive && links.Count(s=>s.IsActive)<=1)throw new ConflictException("Không thu hồi chuyên khoa cuối của bác sĩ hoạt động.","LAST_SPECIALTY_PROTECTED");
                    if(d.IsActive && link.IsPrimary)throw new ConflictException("Hãy chọn chuyên khoa chính khác trước khi thu hồi.","PRIMARY_SPECIALTY_PROTECTED");
                    link.IsActive=false;link.IsPrimary=false;
                }
                else
                {
                    await ValidSpecialtyAsync(specialtyId,ct);
                    foreach(var old in links.Where(s=>s.IsPrimary))old.IsPrimary=false;
                    await flow.SaveAsync(ct); // Free filtered unique index before setting the new primary.
                    link.IsPrimary=true;
                }
            }
            await flow.FinishAsync(ct);
        }
        catch { await flow.AbortAsync();throw; }
    }
    public async Task<DoctorProfileDto> MeAsync(CancellationToken ct=default)
    {
        await flow.RequireRoleAsync("Doctor",ct);
        var d=await doctors.GetByUserIdAsync(flow.CurrentId,cancellationToken:ct)??throw Missing();
        if(!d.IsActive)throw new ForbiddenException("Hồ sơ bác sĩ chưa hoạt động.","PROFILE_INACTIVE");
        return (await doctors.GetProfileAsync(d.Id,ct))!;
    }
    public async Task UpdateBiographyAsync(UpdateDoctorBiographyRequest request,CancellationToken ct=default)
    {
        if(request.Biography?.Length>10000)throw new ValidationException("Tiểu sử tối đa10000 ký tự.");
        var self=await MeAsync(ct);
        try
        {
            await work.BeginTransactionAsync(cancellationToken:ct);await doctors.LockAsync(self.Id,ct);await flow.LockSelfAsync(ct);
            await flow.RequireRoleAsync("Doctor",ct);
            var d=await doctors.GetManagementAsync(self.Id,true,ct)??throw Missing();
            if(d.IsDeleted || !d.IsActive)throw new ForbiddenException();
            d.Biography=ProfileMappings.Optional(request.Biography);await flow.FinishAsync(ct);
        }
        catch { await flow.AbortAsync();throw; }
    }
}

