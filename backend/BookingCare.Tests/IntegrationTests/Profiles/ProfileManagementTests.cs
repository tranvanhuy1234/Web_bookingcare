using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.DTOs.Specialties;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Tests.IntegrationTests.Authentication;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Tests.IntegrationTests.Profiles;
[Collection("SqlServer")]
public sealed class ProfileManagementTests(SqlServerFixture fixture)
{
    private static string Email()=>Guid.NewGuid().ToString("N")+"@example.invalid";
    private static AccountProfileRequest Account(string? email=null)=>new("Synthetic Doctor "+Guid.NewGuid().ToString("N")[..8],email??Email(),"0912345678",AuthTestFactory.Password,AuthTestFactory.Password);
    private static DoctorFields Fields()=>new("BS chuyên khoa",10,"Tiểu sử",250000m);
    private async Task<HttpClient> Admin(AuthTestFactory f)
    {
        var login=await f.LoginAsync();await using var db=fixture.CreateContext();
        db.UserRoles.Add(new UserRole{UserId=login.User.UserId,RoleId=1,AssignedAt=DateTime.UtcNow});await db.SaveChangesAsync();return login.Client;
    }
    private static async Task<int> Specialty(HttpClient a)
    {
        var r=await a.PostAsJsonAsync("/api/admin/specialties",new{name="Profile "+Guid.NewGuid().ToString("N")});
        Assert.Equal(HttpStatusCode.Created,r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<AdminSpecialtyDetailDto>())!.Id;
    }
    private static async Task<ProfileCreatedResponse> Doctor(HttpClient a,int specialty,AccountProfileRequest? account=null)
    {
        var r=await a.PostAsJsonAsync("/api/admin/doctors",new CreateDoctorRequest(account??Account(),Fields(),[specialty],specialty));
        Assert.Equal(HttpStatusCode.Created,r.StatusCode);return (await r.Content.ReadFromJsonAsync<ProfileCreatedResponse>())!;
    }
    private static async Task<HttpClient> Login(AuthTestFactory f,string email)
    {
        var c=f.Client();var r=await AuthTestFactory.SendAsync(c,"login",new LoginRequest(email,AuthTestFactory.Password));
        Assert.Equal(HttpStatusCode.OK,r.StatusCode);c.DefaultRequestHeaders.Authorization=new("Bearer",(await r.Content.ReadFromJsonAsync<AuthResponse>())!.AccessToken);return c;
    }
    [SqlServerFact]
    public async Task Doctor_create_public_privacy_self_whitelist_and_filters()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var sid=await Specialty(a);var account=Account();
        var d=await Doctor(a,sid,account);var guest=f.Client();
        var json=await guest.GetStringAsync("/api/doctors/"+d.Id);
        Assert.DoesNotContain("email",json,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("phoneNumber",json,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("password",json,StringComparison.OrdinalIgnoreCase);
        var user=await Login(f,account.Email);
        var response=await user.PatchAsJsonAsync("/api/doctors/me/biography",new{biography="Cập nhật",consultationFee=0,qualification="Injected",userId=999,isActive=false});
        Assert.Equal(HttpStatusCode.NoContent,response.StatusCode);
        var own=(await user.GetFromJsonAsync<DoctorProfileDto>("/api/doctors/me"))!;Assert.Equal(d.Id,own.Id);Assert.Equal(250000m,own.ConsultationFee);Assert.Equal("BS chuyên khoa",own.Qualification);
        foreach(var q in new[]{"keyword="+Uri.EscapeDataString(account.FullName),"specialtyId="+sid,"minFee=200000&maxFee=300000","minExperience=5&maxExperience=20","sortBy=Fee&sortDirection=DESC&pageSize=1"})
            Assert.Equal(HttpStatusCode.OK,(await guest.GetAsync("/api/doctors?"+q)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await user.GetAsync("/api/admin/doctors")).StatusCode);
        await using var db=fixture.CreateContext();Assert.False((await db.Users.FindAsync(d.UserId))!.IsEmailVerified);
    }
    [SqlServerFact]
    public async Task From_patient_adds_role_revokes_sessions_preserves_profile_and_password()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var sid=await Specialty(a);var p=await f.LoginAsync();
        string hash;await using(var db=fixture.CreateContext())hash=(await db.Users.FindAsync(p.User.UserId))!.PasswordHash;
        var r=await a.PostAsJsonAsync("/api/admin/doctors/from-user/"+p.User.UserId,new CreateDoctorFromUserRequest(Fields(),[sid],sid));
        Assert.Equal(HttpStatusCode.Created,r.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await p.Client.GetAsync("/api/auth/me")).StatusCode);
        await using var verify=fixture.CreateContext();
        Assert.Equal(hash,(await verify.Users.FindAsync(p.User.UserId))!.PasswordHash);Assert.True(await verify.Patients.AnyAsync(x=>x.UserId==p.User.UserId));
        Assert.Equal(2,await verify.UserRoles.CountAsync(x=>x.UserId==p.User.UserId));
        Assert.Equal(HttpStatusCode.Conflict,(await a.PostAsJsonAsync("/api/admin/doctors/from-user/"+p.User.UserId,new CreateDoctorFromUserRequest(Fields(),[sid],sid))).StatusCode);
    }
    [SqlServerFact]
    public async Task Primary_switch_unique_and_link_revocation_preserves_history()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var one=await Specialty(a);var two=await Specialty(a);var d=await Doctor(a,one);var path="/api/admin/doctors/"+d.Id+"/specialties";
        Assert.Equal(HttpStatusCode.Conflict,(await a.DeleteAsync(path+"/"+one)).StatusCode);
        Assert.Equal(HttpStatusCode.Created,(await a.PostAsJsonAsync(path,new AssignDoctorSpecialtyRequest(two))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await a.PostAsJsonAsync(path,new AssignDoctorSpecialtyRequest(two))).StatusCode);
        var swaps=await Task.WhenAll(a.PatchAsync(path+"/"+two+"/primary",null),a.PatchAsync(path+"/"+one+"/primary",null));Assert.All(swaps,r=>Assert.Equal(HttpStatusCode.NoContent,r.StatusCode));
        await a.PatchAsync(path+"/"+two+"/primary",null);
        Assert.Equal(HttpStatusCode.NoContent,(await a.DeleteAsync(path+"/"+one)).StatusCode);
        await using var db=fixture.CreateContext();Assert.Equal(1,await db.DoctorSpecialties.CountAsync(x=>x.DoctorId==d.Id&&x.IsActive&&x.IsPrimary));
        Assert.False((await db.DoctorSpecialties.FindAsync(d.Id,one))!.IsActive);
        Assert.Equal(HttpStatusCode.Created,(await a.PostAsJsonAsync(path,new AssignDoctorSpecialtyRequest(one))).StatusCode);
        Assert.Equal(2,await db.DoctorSpecialties.CountAsync(x=>x.DoctorId==d.Id));
    }
    [SqlServerFact]
    public async Task Doctor_lifecycle_hides_public_preserves_user_and_restores_inactive()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var sid=await Specialty(a);var d=await Doctor(a,sid);var path="/api/admin/doctors/"+d.Id;
        await a.PatchAsync(path+"/deactivate",null);Assert.Equal(HttpStatusCode.NotFound,(await f.Client().GetAsync("/api/doctors/"+d.Id)).StatusCode);
        await a.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.Conflict,(await a.PutAsJsonAsync(path,Fields())).StatusCode);
        await a.PatchAsync(path+"/restore",null);
        var restored=(await a.GetFromJsonAsync<DoctorProfileDto>(path))!;Assert.False(restored.IsActive);Assert.False(restored.IsDeleted);
        await a.PatchAsync(path+"/activate",null);Assert.Equal(HttpStatusCode.OK,(await f.Client().GetAsync("/api/doctors/"+d.Id)).StatusCode);
        await using var db=fixture.CreateContext();Assert.True((await db.Users.FindAsync(d.UserId))!.IsActive);Assert.True(await db.UserRoles.AnyAsync(x=>x.UserId==d.UserId&&x.RoleId==2));
    }
    [SqlServerTheory] [InlineData("schedule")] [InlineData("appointment")] [InlineData("confirmed")]
    public async Task Unhandled_work_blocks_doctor_state_and_specialty_removal(string kind)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);
        await using var db=fixture.CreateContext();var data=await TestScenario.CreateAsync(db);
        if(kind=="schedule") (await db.DoctorSchedules.FindAsync(data.ScheduleId))!.WorkDate=DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        else { (await db.DoctorSchedules.FindAsync(data.ScheduleId))!.IsActive=false;(await db.Appointments.FindAsync(data.AppointmentId))!.Status=kind=="confirmed"?AppointmentStatus.Confirmed:AppointmentStatus.Pending; }
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Conflict,(await a.DeleteAsync("/api/admin/doctors/"+data.DoctorId)).StatusCode);
        if(kind!="schedule")Assert.Equal(HttpStatusCode.Conflict,(await a.DeleteAsync("/api/admin/doctors/"+data.DoctorId+"/specialties/"+data.SpecialtyId)).StatusCode);
    }
    [SqlServerFact]
    public async Task Patient_create_self_completion_admin_filters_and_state()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var account=Account();
        var p=new UpdatePatientRequest(new DateOnly(2000,1,1),Gender.Female,"Hà Nội");
        var response=await a.PostAsJsonAsync("/api/admin/patients",new CreatePatientRequest(account,p));
        Assert.Equal(HttpStatusCode.Created,response.StatusCode);var created=(await response.Content.ReadFromJsonAsync<ProfileCreatedResponse>())!;
        var client=await Login(f,account.Email);var own=(await client.GetFromJsonAsync<PatientProfileDto>("/api/patients/me"))!;Assert.Equal(100,own.ProfileCompletionPercentage);
        Assert.Equal(HttpStatusCode.NoContent,(await client.PutAsJsonAsync("/api/patients/me",new{dateOfBirth="2001-02-03",gender=0,address="Đà Nẵng",userId=999,isActive=false,email="evil@example.invalid"})).StatusCode);
        own=(await client.GetFromJsonAsync<PatientProfileDto>("/api/patients/me"))!;Assert.True(own.IsActive);Assert.Equal(account.Email,own.Email);
        foreach(var q in new[]{"keyword="+Uri.EscapeDataString(account.Email),"gender=0&minAge=20&maxAge=40","isActive=true&pageSize=1&sortBy=DateOfBirth","sortBy=Name&sortDirection=DESC"})
            Assert.Equal(HttpStatusCode.OK,(await a.GetAsync("/api/admin/patients?"+q)).StatusCode);
        await a.PatchAsync("/api/admin/patients/"+created.Id+"/deactivate",null);
        Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync("/api/patients/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/api/auth/me")).StatusCode);
        await a.PatchAsync("/api/admin/patients/"+created.Id+"/activate",null);
        Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/api/patients/me")).StatusCode);
    }
    [SqlServerFact]
    public async Task Patient_from_doctor_keeps_doctor_and_revokes_role_changed_session()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var sid=await Specialty(a);var account=Account();var d=await Doctor(a,sid,account);var client=await Login(f,account.Email);
        var r=await a.PostAsJsonAsync("/api/admin/patients/from-user/"+d.UserId,new UpdatePatientRequest(null,null,null));Assert.Equal(HttpStatusCode.Created,r.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/auth/me")).StatusCode);
        await using var db=fixture.CreateContext();Assert.True(await db.Doctors.AnyAsync(x=>x.Id==d.Id&&x.IsActive));Assert.Equal(2,await db.UserRoles.CountAsync(x=>x.UserId==d.UserId));
        Assert.Equal(HttpStatusCode.Conflict,(await a.PostAsJsonAsync("/api/admin/patients/from-user/"+d.UserId,new UpdatePatientRequest(null,null,null))).StatusCode);
    }
    [SqlServerTheory] [InlineData("/api/admin/doctors")] [InlineData("/api/admin/patients")]
    public async Task Guest_and_patient_cannot_admin_and_no_public_patient(string path)
    {
        await using var f=new AuthTestFactory(fixture);var p=await f.LoginAsync();
        Assert.Equal(HttpStatusCode.Unauthorized,(await f.Client().GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await p.Client.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await p.Client.GetAsync("/api/doctors/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await p.Client.GetAsync("/api/patients/123")).StatusCode);
    }
    [SqlServerTheory] [InlineData("minFee=-1")] [InlineData("minExperience=20&maxExperience=10")] [InlineData("pageSize=101")] [InlineData("sortBy=PasswordHash")]
    public async Task Invalid_doctor_queries_rejected(string query)
    {
        await using var f=new AuthTestFactory(fixture);Assert.Equal(HttpStatusCode.BadRequest,(await f.Client().GetAsync("/api/doctors?"+query)).StatusCode);
    }
    [SqlServerFact]
    public async Task Concurrent_from_user_produces_one_profile()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var sid=await Specialty(a);var p=await f.LoginAsync();
        var results=await Task.WhenAll(Enumerable.Range(0,2).Select(_=>a.PostAsJsonAsync("/api/admin/doctors/from-user/"+p.User.UserId,new CreateDoctorFromUserRequest(Fields(),[sid],sid))));
        Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Created);Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Conflict);
        await using var db=fixture.CreateContext();Assert.Equal(1,await db.Doctors.CountAsync(x=>x.UserId==p.User.UserId));
    }
    private sealed class FailSave : Microsoft.EntityFrameworkCore.Diagnostics.SaveChangesInterceptor
    {
        public bool Enabled {get;set;}
        public override ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int>> SavingChangesAsync(Microsoft.EntityFrameworkCore.Diagnostics.DbContextEventData data,Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> result,CancellationToken cancellationToken=default)
        { if(Enabled)throw new InvalidOperationException("Synthetic profile write failure");return ValueTask.FromResult(result); }
    }
    [SqlServerTheory] [InlineData(true)] [InlineData(false)]
    public async Task Account_profile_creation_failure_rolls_back_all(bool doctor)
    {
        var fault=new FailSave();await using var f=new AuthTestFactory(fixture){AdditionalInterceptor=fault};var a=await Admin(f);var sid=await Specialty(a);var account=Account();fault.Enabled=true;
        var response=doctor?await a.PostAsJsonAsync("/api/admin/doctors",new CreateDoctorRequest(account,Fields(),[sid],sid)):
            await a.PostAsJsonAsync("/api/admin/patients",new CreatePatientRequest(account,new(null,null,null)));
        Assert.Equal(HttpStatusCode.InternalServerError,response.StatusCode);
        await using var db=fixture.CreateContext();Assert.False(await db.Users.AnyAsync(u=>u.Email==account.Email));
    }
    [SqlServerFact]
    public async Task From_user_failure_rolls_back_added_role_and_revocation()
    {
        var fault=new FailSave();await using var f=new AuthTestFactory(fixture){AdditionalInterceptor=fault};var a=await Admin(f);var sid=await Specialty(a);var p=await f.LoginAsync();fault.Enabled=true;
        var r=await a.PostAsJsonAsync("/api/admin/doctors/from-user/"+p.User.UserId,new CreateDoctorFromUserRequest(Fields(),[sid],sid));
        Assert.Equal(HttpStatusCode.InternalServerError,r.StatusCode);fault.Enabled=false;
        Assert.Equal(HttpStatusCode.OK,(await p.Client.GetAsync("/api/auth/me")).StatusCode);
        await using var db=fixture.CreateContext();
        Assert.False(await db.Doctors.AnyAsync(d=>d.UserId==p.User.UserId));
        Assert.False(await db.UserRoles.AnyAsync(x=>x.UserId==p.User.UserId&&x.RoleId==2));
    }
    [SqlServerFact]
    public async Task Patient_pending_blocks_deactivation_without_deleting_history()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);
        await using var db=fixture.CreateContext();var data=await TestScenario.CreateAsync(db);
        (await db.Appointments.FindAsync(data.AppointmentId))!.Status=AppointmentStatus.Pending;await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Conflict,(await a.PatchAsync("/api/admin/patients/"+data.PatientId+"/deactivate",null)).StatusCode);
        Assert.True((await db.Patients.AsNoTracking().SingleAsync(p=>p.Id==data.PatientId)).IsActive);
        Assert.True(await db.Appointments.AnyAsync(x=>x.Id==data.AppointmentId));
    }
    [SqlServerTheory] [InlineData("user-inactive")] [InlineData("user-deleted")] [InlineData("role")] [InlineData("link")] [InlineData("primary")] [InlineData("specialty")]
    public async Task Public_doctors_require_all_eligibility_rules(string state)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var sid=await Specialty(a);var account=Account();var d=await Doctor(a,sid,account);
        await using var db=fixture.CreateContext();
        if(state=="user-inactive")(await db.Users.FindAsync(d.UserId))!.IsActive=false;
        if(state=="user-deleted")(await db.Users.FindAsync(d.UserId))!.IsDeleted=true;
        if(state=="role")await db.UserRoles.Where(r=>r.UserId==d.UserId&&r.RoleId==2).ExecuteDeleteAsync();
        if(state=="link")(await db.DoctorSpecialties.FindAsync(d.Id,sid))!.IsActive=false;
        if(state=="primary")(await db.DoctorSpecialties.FindAsync(d.Id,sid))!.IsPrimary=false;
        if(state=="specialty")(await db.Specialties.FindAsync(sid))!.IsActive=false;
        await db.SaveChangesAsync();Assert.Equal(HttpStatusCode.NotFound,(await f.Client().GetAsync("/api/doctors/"+d.Id)).StatusCode);
    }
    [SqlServerFact]
    public async Task Existing_email_and_unavailable_specialties_do_not_create_profiles()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var sid=await Specialty(a);var p=await f.LoginAsync();
        Assert.Equal(HttpStatusCode.Conflict,(await a.PostAsJsonAsync("/api/admin/doctors",new CreateDoctorRequest(Account(p.User.Email),Fields(),[sid],sid))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await a.PostAsJsonAsync("/api/admin/patients",new CreatePatientRequest(Account(p.User.Email),new(null,null,null)))).StatusCode);
        await a.PatchAsync("/api/admin/specialties/"+sid+"/deactivate",null);
        var account=Account();
        Assert.Equal(HttpStatusCode.Conflict,(await a.PostAsJsonAsync("/api/admin/doctors",new CreateDoctorRequest(account,Fields(),[sid],sid))).StatusCode);
        await using var db=fixture.CreateContext();Assert.False(await db.Users.AnyAsync(x=>x.Email==account.Email));
    }
    [SqlServerFact]
    public async Task Patient_age_filters_validate_bounds_and_filter_in_sql()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var account=Account();
        var p=await a.PostAsJsonAsync("/api/admin/patients",new CreatePatientRequest(account,new(new DateOnly(2000,1,1),Gender.Male,"Test")));
        Assert.Equal(HttpStatusCode.Created,p.StatusCode);
        var response=await a.GetStringAsync("/api/admin/patients?keyword="+Uri.EscapeDataString(account.Email)+"&minAge=20&maxAge=30&gender=0");
        using var json=JsonDocument.Parse(response);Assert.Equal(1,json.RootElement.GetProperty("totalCount").GetInt32());
        foreach(var invalid in new[]{"minAge=2147483647","maxAge=151","minAge=50&maxAge=10","gender=99"})
            Assert.Equal(HttpStatusCode.BadRequest,(await a.GetAsync("/api/admin/patients?"+invalid)).StatusCode);
    }
}

