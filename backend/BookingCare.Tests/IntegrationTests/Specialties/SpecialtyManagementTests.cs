using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookingCare.Application.DTOs.Specialties;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Repositories;
using BookingCare.Tests.IntegrationTests.Authentication;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
namespace BookingCare.Tests.IntegrationTests.Specialties;
[Collection("SqlServer")]
public sealed class SpecialtyManagementTests(SqlServerFixture fixture)
{
    private const string Root="/api/admin/specialties";
    private async Task<HttpClient> Admin(AuthTestFactory f)
    {
        var session=await f.LoginAsync();
        await using var db=fixture.CreateContext();
        db.UserRoles.Add(new UserRole{UserId=session.User.UserId,RoleId=1,AssignedAt=DateTime.UtcNow});
        await db.SaveChangesAsync();
        return session.Client;
    }
    private static string Name()=> "Chuyên khoa "+Guid.NewGuid().ToString("N");
    private static async Task<AdminSpecialtyDetailDto> Create(HttpClient client,string? name=null)
    {
        var r=await client.PostAsJsonAsync(Root,new {name=name??Name(),description="Mô tả <script> dạng văn bản",isActive=false,isDeleted=true,slug="injected",doctorCount=999});
        Assert.Equal(HttpStatusCode.Created,r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<AdminSpecialtyDetailDto>())!;
    }
    [SqlServerFact]
    public async Task Public_projection_and_admin_create_update_keep_slug()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var s=await Create(a);
        Assert.True(s.IsActive);Assert.False(s.IsDeleted);Assert.Null(s.ImageUrl);Assert.Equal(0,s.DoctorCount);
        var guest=f.Client();
        Assert.Equal(HttpStatusCode.OK,(await guest.GetAsync("/api/specialties/"+s.Slug)).StatusCode);
        await using var db=fixture.CreateContext();
        // Direct repository call exposes SQL translation failures instead of only a generic HTTP500.
        var page=await new SpecialtyRepository(db).SearchPublicAsync(new SpecialtyQueryParams{Keyword=s.Slug});
        Assert.Equal(1,page.TotalCount);
        Assert.Equal(HttpStatusCode.OK,(await a.PutAsJsonAsync(Root+"/"+s.Id,new{name=Name(),description="Đã cập nhật",slug="evil",imageUrl="/evil",isActive=false})).StatusCode);
        var updated=(await a.GetFromJsonAsync<AdminSpecialtyDetailDto>(Root+"/"+s.Id))!;
        Assert.Equal(s.Slug,updated.Slug);Assert.True(updated.IsActive);Assert.Null(updated.ImageUrl);
        var publicJson=await guest.GetStringAsync("/api/specialties/"+s.Slug);
        Assert.DoesNotContain("isDeleted",publicJson);Assert.DoesNotContain("deletedAt",publicJson);
    }
    [SqlServerTheory] [InlineData("patient")] [InlineData("doctor")] [InlineData("guest")]
    public async Task All_admin_routes_enforce_authorization(string role)
    {
        await using var f=new AuthTestFactory(fixture);
        var client=f.Client();
        if(role!="guest")
        {
            var session=await f.LoginAsync();client=session.Client;
            if(role=="doctor") { await using var db=fixture.CreateContext();db.UserRoles.Add(new UserRole{UserId=session.User.UserId,RoleId=2,AssignedAt=DateTime.UtcNow});await db.SaveChangesAsync(); }
        }
        var expected=role=="guest"?HttpStatusCode.Unauthorized:HttpStatusCode.Forbidden;
        foreach(var (method,path) in new[]{("GET",""),("GET","/1"),("POST",""),("PUT","/1"),("DELETE","/1"),("PATCH","/1/activate"),("PATCH","/1/deactivate"),("PATCH","/1/restore"),("POST","/1/image"),("DELETE","/1/image")})
        {
            using var message=new HttpRequestMessage(new HttpMethod(method),Root+path);
            Assert.Equal(expected,(await client.SendAsync(message)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/api/specialties")).StatusCode);
    }
    [SqlServerTheory] [InlineData("",null)] [InlineData("   ",null)]
    public async Task Validation(string name,string? description)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PostAsJsonAsync(Root,new{name,description})).StatusCode);
    }
    [SqlServerFact]
    public async Task Duplicate_name_including_deleted_is_protected()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var s=await Create(a);
        Assert.Equal(HttpStatusCode.NoContent,(await a.DeleteAsync(Root+"/"+s.Id)).StatusCode);
        var r=await a.PostAsJsonAsync(Root,new{name=s.Name});
        Assert.Equal(HttpStatusCode.Conflict,r.StatusCode);Assert.Contains("SPECIALTY_NAME_ALREADY_EXISTS",await r.Content.ReadAsStringAsync());
    }
    [SqlServerTheory] [InlineData(true)] [InlineData(false)]
    public async Task Concurrent_creates_name_or_slug_are_serialized(bool sameName)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);
        var name="A "+Guid.NewGuid().ToString("N");
        var responses=await Task.WhenAll(a.PostAsJsonAsync(Root,new{name}),a.PostAsJsonAsync(Root,new{name=sameName?name:name.Replace(' ','-')}));
        if(sameName) { Assert.Single(responses,r=>r.StatusCode==HttpStatusCode.Created);Assert.Single(responses,r=>r.StatusCode==HttpStatusCode.Conflict); }
        else
        {
            Assert.All(responses,r=>Assert.Equal(HttpStatusCode.Created,r.StatusCode));
        }
    }
    [SqlServerFact]
    public async Task Slug_suffix_keeps_deleted_slug_and_update_does_not_change_url()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);
        var name="Test "+Guid.NewGuid().ToString("N");
        var one=await Create(a,name);await a.DeleteAsync(Root+"/"+one.Id);
        var two=await Create(a,name.Replace(' ','-'));
        Assert.Equal(one.Slug+"-2",two.Slug);
    }
    [SqlServerFact]
    public async Task Lifecycle_restore_is_inactive_and_public_hides_state()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var s=await Create(a);var guest=f.Client();
        Assert.Equal(HttpStatusCode.NoContent,(await a.PatchAsync(Root+"/"+s.Id+"/deactivate",null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await guest.GetAsync("/api/specialties/"+s.Slug)).StatusCode);
        await a.DeleteAsync(Root+"/"+s.Id);
        Assert.Equal(HttpStatusCode.Conflict,(await a.PutAsJsonAsync(Root+"/"+s.Id,new{name=Name()})).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await a.PatchAsync(Root+"/"+s.Id+"/activate",null)).StatusCode);
        await a.PatchAsync(Root+"/"+s.Id+"/restore",null);
        var restored=(await a.GetFromJsonAsync<AdminSpecialtyDetailDto>(Root+"/"+s.Id))!;
        Assert.False(restored.IsActive);Assert.False(restored.IsDeleted);Assert.Null(restored.DeletedAt);Assert.Equal(s.Slug,restored.Slug);
        await a.PatchAsync(Root+"/"+s.Id+"/activate",null);
        Assert.Equal(HttpStatusCode.OK,(await guest.GetAsync("/api/specialties/"+s.Slug)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await a.GetAsync(Root+"/2147483647")).StatusCode);
    }
    [SqlServerTheory]
    [InlineData("active",1)] [InlineData("doctor-inactive",0)] [InlineData("doctor-deleted",0)]
    [InlineData("user-inactive",0)] [InlineData("user-deleted",0)] [InlineData("role-removed",0)]
    [InlineData("relation-inactive",0)] [InlineData("locked",1)] [InlineData("multi-role",1)]
    public async Task Doctor_count_respects_public_rules_without_verification_or_lockout(string state,int expected)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);
        await using var db=fixture.CreateContext();var data=await TestScenario.CreateAsync(db);
        var doctor=await db.Doctors.FindAsync(data.DoctorId);var user=await db.Users.FindAsync(data.UserId);
        if(state=="doctor-inactive") doctor!.IsActive=false;
        if(state=="doctor-deleted") doctor!.IsDeleted=true;
        if(state=="user-inactive") user!.IsActive=false;
        if(state=="user-deleted") user!.IsDeleted=true;
        if(state=="locked") user!.LockoutEnd=DateTime.UtcNow.AddMinutes(10);
        if(state=="multi-role") db.UserRoles.Add(new UserRole{UserId=data.UserId,RoleId=3,AssignedAt=DateTime.UtcNow});
        if(state=="role-removed") await db.UserRoles.Where(r=>r.UserId==data.UserId&&r.RoleId==2).ExecuteDeleteAsync();
        if(state=="relation-inactive") (await db.DoctorSpecialties.FindAsync(data.DoctorId,data.SpecialtyId))!.IsActive=false;
        await db.SaveChangesAsync();
        var detail=(await a.GetFromJsonAsync<AdminSpecialtyDetailDto>(Root+"/"+data.SpecialtyId))!;
        Assert.Equal(1,detail.DoctorCount);Assert.Equal(expected,detail.ActiveDoctorCount);
        var pub=(await f.Client().GetFromJsonAsync<SpecialtyDetailDto>("/api/specialties/"+detail.Slug))!;
        Assert.Equal(expected,pub.DoctorCount);
        var response=await a.PatchAsync(Root+"/"+detail.Id+"/deactivate",null);
        Assert.Equal(expected>0?HttpStatusCode.Conflict:HttpStatusCode.NoContent,response.StatusCode);
    }
    [SqlServerTheory] [InlineData(AppointmentStatus.Pending)] [InlineData(AppointmentStatus.Confirmed)]
    public async Task Pending_appointment_blocks_deactivate_and_delete(AppointmentStatus status)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);
        await using var db=fixture.CreateContext();var data=await TestScenario.CreateAsync(db);
        (await db.Doctors.FindAsync(data.DoctorId))!.IsActive=false;
        (await db.Appointments.FindAsync(data.AppointmentId))!.Status=status;await db.SaveChangesAsync();
        foreach(var r in new[]{await a.PatchAsync(Root+"/"+data.SpecialtyId+"/deactivate",null),await a.DeleteAsync(Root+"/"+data.SpecialtyId)})
        { Assert.Equal(HttpStatusCode.Conflict,r.StatusCode);Assert.Contains("SPECIALTY_HAS_PENDING_APPOINTMENTS",await r.Content.ReadAsStringAsync()); }
        Assert.True(await db.Appointments.AnyAsync(x=>x.Id==data.AppointmentId));Assert.True(await db.DoctorSpecialties.AnyAsync(x=>x.SpecialtyId==data.SpecialtyId));
    }
    [SqlServerTheory] [InlineData("pageNumber=0")] [InlineData("pageSize=101")] [InlineData("sortBy=PasswordHash")] [InlineData("sortDirection=BAD")]
    public async Task Reject_invalid_queries(string query)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);
        Assert.Equal(HttpStatusCode.BadRequest,(await f.Client().GetAsync("/api/specialties?"+query)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await a.GetAsync(Root+"?"+query)).StatusCode);
    }
    [SqlServerTheory] [InlineData(SKEncodedImageFormat.Png,".png")] [InlineData(SKEncodedImageFormat.Jpeg,".jpeg")] [InlineData(SKEncodedImageFormat.Webp,".webp")]
    public async Task Images_resize_replace_and_survive_soft_delete(SKEncodedImageFormat format,string ext)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var s=await Create(a);
        using var image=new SKBitmap(1800,1600);image.Erase(SKColors.Teal);using var bytes=image.Encode(format,95);
        async Task<SpecialtyImageResponse> Upload()
        {
            using var body=new MultipartFormDataContent();body.Add(new ByteArrayContent(bytes.ToArray()),"file","sample"+ext);
            var r=await a.PostAsync(Root+"/"+s.Id+"/image",body);Assert.Equal(HttpStatusCode.OK,r.StatusCode);
            return (await r.Content.ReadFromJsonAsync<SpecialtyImageResponse>())!;
        }
        var one=await Upload();Assert.StartsWith("/uploads/specialties/",one.ImageUrl);
        using(var decoded=SKBitmap.Decode(await f.Client().GetByteArrayAsync(one.ImageUrl))) Assert.True(decoded.Width<=1200&&decoded.Height<=800);
        var two=await Upload();Assert.NotEqual(one.ImageUrl,two.ImageUrl);
        Assert.Equal(HttpStatusCode.NotFound,(await f.Client().GetAsync(one.ImageUrl)).StatusCode);
        await a.DeleteAsync(Root+"/"+s.Id);
        Assert.Equal(HttpStatusCode.OK,(await f.Client().GetAsync(two.ImageUrl)).StatusCode);
        await a.PatchAsync(Root+"/"+s.Id+"/restore",null);
        Assert.Equal(two.ImageUrl,(await a.GetFromJsonAsync<AdminSpecialtyDetailDto>(Root+"/"+s.Id))!.ImageUrl);
        Assert.Equal(HttpStatusCode.NoContent,(await a.DeleteAsync(Root+"/"+s.Id+"/image")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await f.Client().GetAsync(two.ImageUrl)).StatusCode);
    }
    [SqlServerFact]
    public async Task Search_filters_sort_pagination_and_empty_results()
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);
        var prefix="Filter "+Guid.NewGuid().ToString("N");
        var one=await Create(a,prefix+" A");var two=await Create(a,prefix+" B");
        var response=await a.GetAsync(Root+"?keyword="+Uri.EscapeDataString(prefix)+"&sortBy=Name&sortDirection=ASC&pageSize=1");
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        using var doc=JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(2,doc.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal(one.Id,doc.RootElement.GetProperty("items")[0].GetProperty("id").GetInt32());
        await a.DeleteAsync(Root+"/"+two.Id);
        var deleted=await a.GetStringAsync(Root+"?keyword="+Uri.EscapeDataString(prefix)+"&isDeleted=true&isActive=false");
        using var d=JsonDocument.Parse(deleted);Assert.Equal(1,d.RootElement.GetProperty("totalCount").GetInt32());
        var publicList=await f.Client().GetStringAsync("/api/specialties?keyword="+Uri.EscapeDataString(prefix)+"&sortBy=DoctorCount&sortDirection=DESC&pageNumber=99");
        using var p=JsonDocument.Parse(publicList);Assert.Equal(0,p.RootElement.GetProperty("items").GetArrayLength());
    }
    [SqlServerTheory]
    [InlineData("fake.png",5,415)] [InlineData("evil.svg",5,415)] [InlineData("evil.exe",5,415)]
    [InlineData("../bad.png",5,400)] [InlineData("empty.png",0,400)] [InlineData("big.png",5242881,413)]
    public async Task Invalid_images_return_safe_errors(string name,int length,int expected)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var s=await Create(a);
        using var body=new MultipartFormDataContent();body.Add(new ByteArrayContent(new byte[length]),"file",name);
        var response=await a.PostAsync(Root+"/"+s.Id+"/image",body);Assert.Equal(expected,(int)response.StatusCode);
        Assert.DoesNotContain("D:\\",await response.Content.ReadAsStringAsync());
    }
    [SqlServerTheory] [InlineData(false)] [InlineData(true)]
    public async Task Concurrent_images_and_delete_preserve_final_reference(bool delete)
    {
        await using var f=new AuthTestFactory(fixture);var a=await Admin(f);var s=await Create(a);
        using var bitmap=new SKBitmap(32,32);bitmap.Erase(SKColors.Teal);using var bytes=bitmap.Encode(SKEncodedImageFormat.Png,100);
        async Task<HttpResponseMessage> Upload() { using var body=new MultipartFormDataContent();body.Add(new ByteArrayContent(bytes.ToArray()),"file","safe.png");return await a.PostAsync(Root+"/"+s.Id+"/image",body); }
        var results=await Task.WhenAll(Upload(),delete?a.DeleteAsync(Root+"/"+s.Id):Upload());
        if(delete) { Assert.Equal(HttpStatusCode.NoContent,results[1].StatusCode);Assert.True(results[0].StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict); }
        else Assert.All(results,r=>Assert.Equal(HttpStatusCode.OK,r.StatusCode));
        var current=(await a.GetFromJsonAsync<AdminSpecialtyDetailDto>(Root+"/"+s.Id))!;
        Assert.Equal(delete,current.IsDeleted);
        if(current.ImageUrl!=null) Assert.Equal(HttpStatusCode.OK,(await f.Client().GetAsync(current.ImageUrl)).StatusCode);
    }
    private sealed class FailSave : Microsoft.EntityFrameworkCore.Diagnostics.SaveChangesInterceptor
    {
        public bool Enabled {get;set;}
        public override ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int>> SavingChangesAsync(
            Microsoft.EntityFrameworkCore.Diagnostics.DbContextEventData data,
            Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> result,CancellationToken cancellationToken=default)
        { if(Enabled) throw new InvalidOperationException("Synthetic specialty write fault");return ValueTask.FromResult(result); }
    }
    private sealed class FaultStorage : BookingCare.Application.Interfaces.Storage.IFileStorageService
    {
        public bool UploadFails {get;set;}
        public bool DeleteFails {get;set;}
        public string Url {get;}="/uploads/specialties/"+Guid.NewGuid().ToString("N")+".png";
        public List<string> Deleted {get;}=[];
        public Task<BookingCare.Application.Models.Storage.FileUploadResult> UploadAsync(BookingCare.Application.Models.Storage.FileUploadRequest request,CancellationToken cancellationToken=default)
        { Assert.Equal(BookingCare.Application.Models.Storage.FileCategory.Specialty,request.Category);if(UploadFails)throw new IOException("Synthetic storage failure");return Task.FromResult(new BookingCare.Application.Models.Storage.FileUploadResult(Url)); }
        public Task DeleteAsync(string url,CancellationToken cancellationToken=default)
        { if(DeleteFails)throw new IOException("Synthetic cleanup failure");Deleted.Add(url);return Task.CompletedTask; }
    }
    [SqlServerTheory] [InlineData("database")] [InlineData("storage")] [InlineData("cleanup")]
    public async Task Image_failure_compensation_preserves_database_reference(string fault)
    {
        var storage=new FaultStorage{UploadFails=fault=="storage",DeleteFails=fault=="cleanup"};var fail=new FailSave();
        await using var f=new AuthTestFactory(fixture){StorageOverride=storage,AdditionalInterceptor=fail};
        var a=await Admin(f);var s=await Create(a);var old="/uploads/specialties/"+Guid.NewGuid().ToString("N")+".png";
        await using(var db=fixture.CreateContext()) { (await db.Specialties.FindAsync(s.Id))!.ImageUrl=old;await db.SaveChangesAsync(); }
        fail.Enabled=fault=="database";
        using var body=new MultipartFormDataContent();body.Add(new ByteArrayContent([1]),"file","safe.png");
        var response=await a.PostAsync(Root+"/"+s.Id+"/image",body);
        Assert.Equal(fault=="cleanup"?HttpStatusCode.OK:HttpStatusCode.InternalServerError,response.StatusCode);
        await using var verify=fixture.CreateContext();
        Assert.Equal(fault=="cleanup"?storage.Url:old,(await verify.Specialties.FindAsync(s.Id))!.ImageUrl);
        if(fault=="database")Assert.Contains(storage.Url,storage.Deleted);
        Assert.DoesNotContain(old,storage.Deleted);
    }
    [SqlServerTheory] [InlineData("Name")] [InlineData("Slug")]
    public async Task Sql_unique_conflict_is_classified_by_exact_index(string field)
    {
        await using var db=fixture.CreateContext();var unique=Guid.NewGuid().ToString("N");
        db.Specialties.Add(new Specialty{Name=unique,Slug=unique});await db.SaveChangesAsync();
        db.Specialties.Add(new Specialty{Name=field=="Name"?unique:unique+"other",Slug=field=="Slug"?unique:unique+"other"});
        var error=await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());
        Assert.Equal(field=="Name"?"SPECIALTY_NAME_ALREADY_EXISTS":"SPECIALTY_SLUG_ALREADY_EXISTS",new SpecialtyRepository(db).UniqueConflictCode(error));
    }
}

