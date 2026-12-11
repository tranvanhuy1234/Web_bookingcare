using System.Net;
using System.Net.Http.Json;
using BookingCare.Application.DTOs.Users;
using BookingCare.Application.Common.Pagination;
using BookingCare.Domain.Entities;
using BookingCare.Tests.IntegrationTests.Authentication;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
namespace BookingCare.Tests.IntegrationTests.Users;
[Collection("SqlServer")]
public sealed class UserManagementTests(SqlServerFixture fixture)
{
    private async Task<(HttpClient Client,int Id)> Admin(AuthTestFactory factory)
    {
        var session=await factory.LoginAsync();
        await using var db=fixture.CreateContext();
        db.UserRoles.Add(new UserRole{UserId=session.User.UserId,RoleId=1,AssignedAt=DateTime.UtcNow});
        await db.SaveChangesAsync();
        return(session.Client,session.User.UserId);
    }
    [SqlServerFact]
    public async Task Profile_ownership_mass_assignment_and_authorization()
    {
        await using var f=new AuthTestFactory(fixture); var s=await f.LoginAsync();
        Assert.Equal(HttpStatusCode.Unauthorized,(await f.Client().GetAsync("/api/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await s.Client.GetAsync("/api/users")).StatusCode);
        var response=await s.Client.PutAsJsonAsync("/api/users/me",new{fullName="Nguyễn Ánh",phoneNumber="+84 912 345 678",isActive=false,isEmailVerified=false,passwordHash="attack",roles=new[]{"Admin"}});
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        var profile=(await response.Content.ReadFromJsonAsync<UserProfileDto>())!;
        Assert.Equal("Nguyễn Ánh",profile.FullName); Assert.Equal(new[]{"Patient"},profile.Roles);
        await using var db=fixture.CreateContext(); var user=await db.Users.FindAsync(s.User.UserId);
        Assert.True(user!.IsActive); Assert.False(user.IsEmailVerified); Assert.NotEqual("attack",user.PasswordHash);
        Assert.Equal(HttpStatusCode.OK,(await s.Client.GetAsync("/api/auth/me")).StatusCode);
    }
    [SqlServerTheory]
    [InlineData("",null)] [InlineData("   ",null)] [InlineData("Valid","abcdef")] [InlineData("Valid","+")]
    public async Task Profile_invalid(string name,string? phone)
    {
        await using var f=new AuthTestFactory(fixture); var s=await f.LoginAsync();
        Assert.Equal(HttpStatusCode.BadRequest,(await s.Client.PutAsJsonAsync("/api/users/me",new{fullName=name,phoneNumber=phone})).StatusCode);
    }
    [SqlServerTheory]
    [InlineData("keyword=unique-phone")] [InlineData("roleId=3")]
    [InlineData("isActive=true")] [InlineData("isLocked=false")] [InlineData("sortBy=Email&sortDirection=ASC&pageSize=1")]
    [InlineData("fromDate=2000-01-01&toDate=2099-01-01")]
    public async Task List_filters_sort_and_projection(string query)
    {
        await using var f=new AuthTestFactory(fixture); var a=await Admin(f);
        var s=await f.LoginAsync();
        await s.Client.PutAsJsonAsync("/api/users/me",new{fullName="unique-phone",phoneNumber="0912345678"});
        var r=await a.Client.GetAsync("/api/users?"+query);
        Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var body=await r.Content.ReadAsStringAsync(); Assert.DoesNotContain("passwordHash",body,StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain("tokenHash",body,StringComparison.OrdinalIgnoreCase);
        using var page=System.Text.Json.JsonDocument.Parse(body);
        Assert.True(page.RootElement.GetProperty("totalCount").GetInt32()>0);
        var items=page.RootElement.GetProperty("items");
        Assert.True(items.GetArrayLength()>0); Assert.True(items.GetArrayLength()<=page.RootElement.GetProperty("pageSize").GetInt32());
    }
    [SqlServerTheory]
    [InlineData("pageNumber=0")] [InlineData("pageSize=101")] [InlineData("sortBy=PasswordHash")]
    [InlineData("sortDirection=DROP")] [InlineData("fromDate=2099-01-01&toDate=2000-01-01")]
    public async Task Invalid_queries_return_400(string query)
    {
        await using var f=new AuthTestFactory(fixture); var a=await Admin(f);
        Assert.Equal(HttpStatusCode.BadRequest,(await a.Client.GetAsync("/api/users?"+query)).StatusCode);
    }
    [SqlServerTheory]
    [InlineData("deactivate")] [InlineData("delete")]
    public async Task State_revokes_access_and_refresh_restore_stays_inactive(string action)
    {
        await using var f=new AuthTestFactory(fixture); var a=await Admin(f); var s=await f.LoginAsync(); int id=s.User.UserId;
        var result=action=="delete"?await a.Client.DeleteAsync("/api/users/"+id):await a.Client.PatchAsync("/api/users/"+id+"/"+action,null);
        Assert.Equal(HttpStatusCode.NoContent,result.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await s.Client.GetAsync("/api/auth/me")).StatusCode);
        s.Client.DefaultRequestHeaders.Authorization=null;
        Assert.Equal(HttpStatusCode.Unauthorized,(await AuthTestFactory.SendAsync(s.Client,"refresh")).StatusCode);
        if(action=="delete") {
            Assert.Equal(HttpStatusCode.Conflict,(await a.Client.PatchAsync("/api/users/"+id+"/activate",null)).StatusCode);
            var d=(await a.Client.GetFromJsonAsync<UserDetailDto>("/api/users/"+id))!;
            Assert.True(d.Account.IsDeleted);
            Assert.Equal(HttpStatusCode.NoContent,(await a.Client.PatchAsync("/api/users/"+id+"/restore",null)).StatusCode);
        }
        await using var db=fixture.CreateContext(); var u=await db.Users.FindAsync(id);
        Assert.NotNull(u); Assert.False(u.IsActive); Assert.False(u.IsDeleted);
        Assert.False(await db.RefreshTokens.AnyAsync(x=>x.UserId==id && x.RevokedAt==null));
        Assert.True(await db.Patients.AnyAsync(x=>x.UserId==id));
        Assert.Equal(HttpStatusCode.NoContent,(await a.Client.PatchAsync("/api/users/"+id+"/activate",null)).StatusCode);
    }
    [SqlServerFact]
    public async Task Self_protection_unlock_and_not_found()
    {
        await using var f=new AuthTestFactory(fixture); var a=await Admin(f);
        Assert.Equal(HttpStatusCode.Conflict,(await a.Client.DeleteAsync("/api/users/"+a.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await a.Client.PatchAsync("/api/users/"+a.Id+"/deactivate",null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await a.Client.DeleteAsync("/api/users/"+a.Id+"/roles/1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await a.Client.GetAsync("/api/users/2147483647")).StatusCode);
        var s=await f.LoginAsync();
        await using(var db=fixture.CreateContext()) { var u=await db.Users.FindAsync(s.User.UserId); u!.IsActive=false;u.IsEmailVerified=false;u.FailedLoginAttempts=5;u.LockoutEnd=DateTime.UtcNow.AddMinutes(10);await db.SaveChangesAsync(); }
        Assert.Equal(HttpStatusCode.NoContent,(await a.Client.PatchAsync("/api/users/"+s.User.UserId+"/unlock",null)).StatusCode);
        await using(var db=fixture.CreateContext()) { var u=await db.Users.FindAsync(s.User.UserId);Assert.Null(u!.LockoutEnd);Assert.Equal(0,u.FailedLoginAttempts);Assert.False(u.IsActive);Assert.False(u.IsEmailVerified); }
    }
    [SqlServerFact]
    public async Task Role_rules_and_revocation()
    {
        await using var f=new AuthTestFactory(fixture); var a=await Admin(f); var s=await f.LoginAsync();var path="/api/users/"+s.User.UserId+"/roles";
        Assert.Equal(HttpStatusCode.OK,(await a.Client.GetAsync("/api/roles")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await a.Client.DeleteAsync(path+"/3")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await a.Client.PostAsJsonAsync(path,new{roleId=3})).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await a.Client.PostAsJsonAsync(path,new{roleId=2})).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await a.Client.PostAsJsonAsync(path,new{roleId=9999})).StatusCode);
        Assert.Equal(HttpStatusCode.Created,(await a.Client.PostAsJsonAsync(path,new{roleId=1})).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await s.Client.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,(await a.Client.DeleteAsync(path+"/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await a.Client.DeleteAsync(path+"/1")).StatusCode);
        await using var db=fixture.CreateContext();
        Assert.Equal(1,await db.UserRoles.CountAsync(x=>x.UserId==s.User.UserId));
    }
    [SqlServerFact]
    public async Task Two_admins_deactivate_each_other_serialized_and_rechecked()
    {
        await using var f=new AuthTestFactory(fixture); var a=await Admin(f);var b=await Admin(f);
        var results=await Task.WhenAll(a.Client.PatchAsync("/api/users/"+b.Id+"/deactivate",null),b.Client.PatchAsync("/api/users/"+a.Id+"/deactivate",null));
        Assert.Single(results,r=>r.StatusCode==HttpStatusCode.NoContent);
        Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Unauthorized);
        await using var db=fixture.CreateContext();Assert.Equal(1,await db.Users.CountAsync(x=>(x.Id==a.Id||x.Id==b.Id)&&x.IsActive));
    }
    [SqlServerFact]
    public async Task Concurrent_duplicate_role_assignment_is_conflict_and_one_relation()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var s=await f.LoginAsync();
        var results=await Task.WhenAll(Enumerable.Range(0,2).Select(_=>a.Client.PostAsJsonAsync("/api/users/"+s.User.UserId+"/roles",new{roleId=1})));
        Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Created);Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Conflict);
        await using var db=fixture.CreateContext();Assert.Equal(1,await db.UserRoles.CountAsync(x=>x.UserId==s.User.UserId&&x.RoleId==1));
    }
    [SqlServerTheory]
    [InlineData(SKEncodedImageFormat.Png,".png")] [InlineData(SKEncodedImageFormat.Jpeg,".jpg")] [InlineData(SKEncodedImageFormat.Webp,".webp")]
    public async Task Avatar_decode_resize_serve_replace_remove(SKEncodedImageFormat format,string ext)
    {
        await using var f=new AuthTestFactory(fixture);var s=await f.LoginAsync();
        using var image=new SKBitmap(900,600);image.Erase(SKColors.Teal);using var bytes=image.Encode(format,90);
        async Task<HttpResponseMessage> Upload() { using var body=new MultipartFormDataContent();body.Add(new ByteArrayContent(bytes.ToArray()),"file","sample"+ext);return await s.Client.PostAsync("/api/users/me/avatar",body); }
        var r=await Upload(); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var url=(await r.Content.ReadFromJsonAsync<AvatarResponse>())!.AvatarUrl!;
        var publicClient=f.Client();
        var raw=await publicClient.GetByteArrayAsync(url);using var decoded=SKBitmap.Decode(raw);Assert.True(decoded.Width<=512&&decoded.Height<=512);
        Assert.Equal(HttpStatusCode.OK,(await Upload()).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await publicClient.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,(await s.Client.DeleteAsync("/api/users/me/avatar")).StatusCode);
        Assert.Null((await s.Client.GetFromJsonAsync<UserProfileDto>("/api/users/me"))!.AvatarUrl);
    }
    [SqlServerTheory]
    [InlineData("fake.png",10,415)] [InlineData("evil.svg",10,415)] [InlineData("evil.exe",10,415)] [InlineData("../evil.png",10,400)]
    [InlineData("empty.png",0,400)] [InlineData("big.png",5242881,413)]
    public async Task Avatar_rejects_invalid(string name,int size,int expected)
    {
        await using var f=new AuthTestFactory(fixture);var s=await f.LoginAsync();
        using var body=new MultipartFormDataContent();body.Add(new ByteArrayContent(new byte[size]),"file",name);
        Assert.Equal(expected,(int)(await s.Client.PostAsync("/api/users/me/avatar",body)).StatusCode);
    }
    private sealed class FailSave : Microsoft.EntityFrameworkCore.Diagnostics.SaveChangesInterceptor
    {
        public bool Enabled { get; set; }
        public override ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int>> SavingChangesAsync(
            Microsoft.EntityFrameworkCore.Diagnostics.DbContextEventData eventData,
            Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> result,CancellationToken cancellationToken=default)
        {
            if(Enabled) throw new InvalidOperationException("Synthetic write fault");
            return ValueTask.FromResult(result);
        }
    }
    [SqlServerFact]
    public async Task Last_admin_count_includes_unverified_and_excludes_locked_inactive_and_deleted()
    {
        await using var db=fixture.CreateContext();
        await using var transaction=await db.Database.BeginTransactionAsync();
        // All rows are synthetic in the guarded test DB; rollback restores prior fixture records.
        await db.Users.Where(u=>u.UserRoles.Any(r=>r.RoleId==1)).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.IsActive,false));
        User New(string variant)=>new(){FullName="Synthetic "+variant,Email=Guid.NewGuid()+"@example.invalid",
            NormalizedEmail=Guid.NewGuid()+"@EXAMPLE.INVALID",PasswordHash="synthetic",IsEmailVerified=false,IsActive=true};
        var valid=New("valid");var locked=New("locked");locked.LockoutEnd=DateTime.UtcNow.AddMinutes(10);
        var inactive=New("inactive");inactive.IsActive=false;var deleted=New("deleted");deleted.IsDeleted=true;
        foreach(var u in new[]{valid,locked,inactive,deleted}) u.UserRoles.Add(new UserRole{RoleId=1,AssignedAt=DateTime.UtcNow});
        db.Users.AddRange(valid,locked,inactive,deleted);await db.SaveChangesAsync();
        var repo=new BookingCare.Infrastructure.Repositories.UserRepository(db);
        Assert.Equal(1,await repo.CountEligibleAdminsAsync(DateTime.UtcNow));
        var target=await repo.GetWithRolesAsync(valid.Id,true,false);
        var guard=new BookingCare.Application.Services.Users.UserManagementGuard(repo,null!,null!);
        var error=await Assert.ThrowsAsync<BookingCare.Application.Exceptions.ConflictException>(()=>guard.ProtectAdminAsync(target!,default));
        Assert.Equal("LAST_ADMIN_PROTECTED",error.ErrorCode);
        await transaction.RollbackAsync();
    }
    [SqlServerFact]
    public async Task Pixel_limit_rejects_large_compressed_image_before_decode()
    {
        await using var f=new AuthTestFactory(fixture);var s=await f.LoginAsync();
        using var bitmap=new SKBitmap(5000,5000);bitmap.Erase(SKColors.White);using var data=bitmap.Encode(SKEncodedImageFormat.Png,100);
        using var body=new MultipartFormDataContent();body.Add(new ByteArrayContent(data.ToArray()),"file","oversized.png");
        Assert.Equal(HttpStatusCode.BadRequest,(await s.Client.PostAsync("/api/users/me/avatar",body)).StatusCode);
    }
    [SqlServerTheory]
    [InlineData("deactivate")] [InlineData("role")]
    public async Task Failed_save_rolls_back_immediate_session_revocation(string operation)
    {
        var fail=new FailSave(); await using var f=new AuthTestFactory(fixture){AdditionalInterceptor=fail};
        var a=await Admin(f);var s=await f.LoginAsync();fail.Enabled=true;
        var response=operation=="role" ? await a.Client.PostAsJsonAsync("/api/users/"+s.User.UserId+"/roles",new{roleId=1})
            : await a.Client.PatchAsync("/api/users/"+s.User.UserId+"/deactivate",null);
        Assert.Equal(HttpStatusCode.InternalServerError,response.StatusCode); fail.Enabled=false;
        await using var db=fixture.CreateContext();
        Assert.True((await db.Users.FindAsync(s.User.UserId))!.IsActive);
        Assert.False(await db.UserRoles.AnyAsync(r=>r.UserId==s.User.UserId&&r.RoleId==1));
        Assert.True(await db.RefreshTokens.AnyAsync(r=>r.UserId==s.User.UserId&&r.RevokedAt==null));
        Assert.Equal(HttpStatusCode.OK,(await s.Client.GetAsync("/api/users/me")).StatusCode);
    }
    [SqlServerTheory]
    [InlineData("deactivate")] [InlineData("delete")] [InlineData("role")]
    public async Task Pending_appointment_blocks_both_user_and_role_changes(string operation)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);
        await using var db=fixture.CreateContext();var scenario=await TestScenario.CreateAsync(db);
        var appointment=await db.Appointments.FindAsync(scenario.AppointmentId);
        appointment!.Status=BookingCare.Domain.Enums.AppointmentStatus.Pending;
        db.UserRoles.Add(new UserRole{UserId=scenario.UserId,RoleId=3,AssignedAt=DateTime.UtcNow});
        await db.SaveChangesAsync();
        var path="/api/users/"+scenario.UserId;
        var response=operation=="delete" ? await a.Client.DeleteAsync(path) : operation=="role" ? await a.Client.DeleteAsync(path+"/roles/2")
            : await a.Client.PatchAsync(path+"/deactivate",null);
        Assert.Equal(HttpStatusCode.Conflict,response.StatusCode);
        Assert.Contains("USER_HAS_PENDING_APPOINTMENTS",await response.Content.ReadAsStringAsync());
    }
    [SqlServerTheory]
    [InlineData("deactivate")] [InlineData("role")]
    public async Task Refresh_racing_security_mutation_cannot_leave_active_family(string action)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var s=await f.LoginAsync();
        s.Client.DefaultRequestHeaders.Authorization=null;
        var refresh=AuthTestFactory.SendAsync(s.Client,"refresh");
        var mutation=action=="role" ? a.Client.PostAsJsonAsync("/api/users/"+s.User.UserId+"/roles",new{roleId=1})
            : a.Client.PatchAsync("/api/users/"+s.User.UserId+"/deactivate",null);
        await Task.WhenAll(refresh,mutation);
        Assert.True(refresh.Result.StatusCode is HttpStatusCode.OK or HttpStatusCode.Unauthorized);
        Assert.True(mutation.Result.IsSuccessStatusCode);
        await using var db=fixture.CreateContext();
        Assert.False(await db.RefreshTokens.AnyAsync(r=>r.UserId==s.User.UserId&&r.RevokedAt==null));
    }
    [SqlServerFact]
    public async Task Concurrent_avatars_leave_final_reference_present()
    {
        await using var f=new AuthTestFactory(fixture);var s=await f.LoginAsync();
        using var image=new SKBitmap(32,32);image.Erase(SKColors.Teal);using var bytes=image.Encode(SKEncodedImageFormat.Png,100);
        async Task<HttpResponseMessage> Upload() { using var body=new MultipartFormDataContent();body.Add(new ByteArrayContent(bytes.ToArray()),"file","avatar.png");return await s.Client.PostAsync("/api/users/me/avatar",body); }
        var results=await Task.WhenAll(Upload(),Upload());Assert.All(results,r=>Assert.Equal(HttpStatusCode.OK,r.StatusCode));
        var profile=(await s.Client.GetFromJsonAsync<UserProfileDto>("/api/users/me"))!;
        Assert.Equal(HttpStatusCode.OK,(await f.Client().GetAsync(profile.AvatarUrl)).StatusCode);
    }
    private sealed class FakeStorage : BookingCare.Application.Interfaces.Storage.IFileStorageService
    {
        public bool FailUpload {get;set;}
        public bool FailDelete {get;set;}
        public string NewUrl {get;}="/uploads/avatars/"+Guid.NewGuid().ToString("N")+".png";
        public List<string> Deleted {get;}=[];
        public Task<BookingCare.Application.Models.Storage.FileUploadResult> UploadAsync(BookingCare.Application.Models.Storage.FileUploadRequest request,CancellationToken cancellationToken=default)
        {
            if(FailUpload) throw new IOException("Synthetic storage fault");
            return Task.FromResult(new BookingCare.Application.Models.Storage.FileUploadResult(NewUrl));
        }
        public Task DeleteAsync(string url,CancellationToken cancellationToken=default) { if(FailDelete) throw new IOException("Synthetic cleanup fault");Deleted.Add(url);return Task.CompletedTask; }
    }
    [SqlServerTheory]
    [InlineData("database")] [InlineData("storage")] [InlineData("cleanup")]
    public async Task Avatar_fault_compensation_preserves_correct_reference(string failure)
    {
        var storage=new FakeStorage{FailUpload=failure=="storage",FailDelete=failure=="cleanup"};var save=new FailSave();
        await using var f=new AuthTestFactory(fixture){StorageOverride=storage,AdditionalInterceptor=save};
        var s=await f.LoginAsync();var old="/uploads/avatars/"+Guid.NewGuid().ToString("N")+".png";
        await using(var db=fixture.CreateContext()) { var u=await db.Users.FindAsync(s.User.UserId);u!.AvatarUrl=old;await db.SaveChangesAsync(); }
        save.Enabled=failure=="database";
        using var body=new MultipartFormDataContent();body.Add(new ByteArrayContent([1]),"file","avatar.png");
        var response=await s.Client.PostAsync("/api/users/me/avatar",body);
        Assert.Equal(failure=="cleanup" ? HttpStatusCode.OK : HttpStatusCode.InternalServerError,response.StatusCode);
        await using var verify=fixture.CreateContext();
        Assert.Equal(failure=="cleanup" ? storage.NewUrl : old,(await verify.Users.FindAsync(s.User.UserId))!.AvatarUrl);
        if(failure=="database") Assert.Contains(storage.NewUrl,storage.Deleted);
        Assert.DoesNotContain(old,storage.Deleted);
    }
    [SqlServerFact]
    public async Task Concurrent_role_removals_recheck_actor()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var b=await Admin(f);
        var results=await Task.WhenAll(a.Client.DeleteAsync("/api/users/"+b.Id+"/roles/1"),b.Client.DeleteAsync("/api/users/"+a.Id+"/roles/1"));
        Assert.Single(results,r=>r.StatusCode==HttpStatusCode.NoContent);
        Assert.Single(results,r=>r.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized);
        await using var db=fixture.CreateContext();Assert.Equal(1,await db.UserRoles.CountAsync(r=>(r.UserId==a.Id||r.UserId==b.Id)&&r.RoleId==1));
    }
}

