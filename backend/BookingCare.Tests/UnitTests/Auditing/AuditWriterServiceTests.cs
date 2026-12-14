using System.Text.Json;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.AuditLogs;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Models.Auditing;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Auditing;
using BookingCare.Application.Services.Users;
using BookingCare.Domain.Entities;
using BookingCare.Tests.UnitTests.Schedules;
namespace BookingCare.Tests.UnitTests.Auditing;
public sealed class AuditWriterServiceTests
{
    private sealed class Context:IAuditContextAccessor {public AuditRequestContext Current {get;set;}=new(30,"127.0.0.1","Browser","/api/admin/users/10?token=SECRET","PATCH",new('a',32));}
    [Fact]public async Task Writer_stages_sanitized_append_without_saving_or_committing_and_actor_is_caller()
    {
        var repo=InterfaceFake.Create<IAuditLogRepository>(out var r);var rows=new List<AuditLog>();
        r.Calls["AddAsync"]=a=>{rows.Add((AuditLog)a[0]!);return Task.CompletedTask;};
        var options=new AuditOptions();var buffer=new AuditEventBuffer(options);var writer=new AuditLogWriter(repo,new Context(),new AuditDataSanitizer(options),options,new FixedClock(),buffer);
        writer.Stage(new(AuditActions.Deactivated,"User","10","{\"IsActive\":true,\"PasswordHash\":\"SECRET\"}","{\"IsActive\":false}"));
        Assert.Empty(rows);await writer.FlushAsync();var row=Assert.Single(rows);
        Assert.Equal(30,row.UserId);Assert.Equal("10",row.EntityId);Assert.Null(row.StatusCode);Assert.True(row.IsSuccess);
        Assert.DoesNotContain("SECRET",JsonSerializer.Serialize(row));Assert.True(writer.HasRecorded(AuditActions.Deactivated));Assert.False(writer.HasPending);
        await writer.FlushAsync();Assert.Single(rows);
    }
    [Fact]public void Anonymous_failure_and_system_context_do_not_impersonate_an_admin()
    {
        var o=new AuditOptions();var repo=InterfaceFake.Create<IAuditLogRepository>(out _);var c=new Context();
        var writer=new AuditLogWriter(repo,c,new AuditDataSanitizer(o),o,new FixedClock(),new AuditEventBuffer(o));
        var failure=writer.Create(new(AuditActions.LoginFailed,"Authentication",IsSuccess:false,Anonymous:true,StatusCode:401));
        Assert.Null(failure.UserId);Assert.False(failure.IsSuccess);Assert.Equal(401,failure.StatusCode);
        c.Current=new(null,null,null,null,null,new('b',32));var system=writer.Create(new(AuditActions.Created,"Notification","100"));
        Assert.Null(system.UserId);Assert.Null(system.RequestPath);Assert.Null(system.IpAddress);Assert.Null(system.UserAgent);
    }
    [Fact]public void Deferred_identity_and_actor_are_resolved_only_when_creating_final_record()
    {
        var id=0;var o=new AuditOptions();var repo=InterfaceFake.Create<IAuditLogRepository>(out _);
        var writer=new AuditLogWriter(repo,new Context(),new AuditDataSanitizer(o),o,new FixedClock(),new AuditEventBuffer(o));
        var e=new AuditEvent(AuditActions.Registered,"User"){ResolveEntityId=()=>id.ToString(),ResolveActor=()=>id};
        id=99;var row=writer.Create(e);Assert.Equal("99",row.EntityId);Assert.Equal(99,row.UserId);
    }
    [Fact]public void Buffer_is_bounded_cleared_after_abort_and_never_deduplicates_different_entities_by_correlation()
    {
        var b=new AuditEventBuffer(new());
        b.Stage(new(AuditActions.Created,"User","1"));b.Stage(new(AuditActions.Created,"Doctor","2"));Assert.Equal(2,b.Pending.Count);
        b.Flushed();Assert.True(b.HasRecorded(AuditActions.Created));b.Discard();Assert.False(b.HasRecorded(AuditActions.Created));
        for(var i=0;i<256;i++)b.Stage(new(AuditActions.Created,"User",i.ToString()));
        Assert.Throws<InvalidOperationException>(()=>b.Stage(new(AuditActions.Created,"User","999")));
    }
    [Fact]public void Disabled_options_are_explicit_and_unknown_actions_fail_closed()
    {
        var b=new AuditEventBuffer(new(){Enabled=false});b.Stage(new(AuditActions.Created,"User","1"));Assert.Empty(b.Pending);
        var enabled=new AuditEventBuffer(new());Assert.Throws<ArgumentException>(()=>enabled.Stage(new("CLIENT-CHOICE","User")));
    }
    private static (AuditLogService Service,InterfaceFake Repo,InterfaceFake Users) Service(bool admin=true,bool active=true)
    {
        var logs=InterfaceFake.Create<IAuditLogRepository>(out var r);
        var users=InterfaceFake.Create<IUserRepository>(out var u);u.Calls["GetWithRolesAsync"]=_=>Task.FromResult<User?>(new(){Id=30,IsActive=active,UserRoles=admin?[new(){Role=new(){Name="Admin"}}]:[new(){Role=new(){Name="Patient"}}]});
        var sec=InterfaceFake.Create<IAuthSecurityStore>(out _);var current=InterfaceFake.Create<ICurrentUserService>(out var c);c.Calls["get_UserId"]=_=>(int?)30;
        return(new(logs,new(users,sec,current),new AuditDataSanitizer(new()),new()),r,u);
    }
    [Theory][InlineData(false,true)][InlineData(true,false)]
    public async Task Read_requires_current_active_admin_before_repository(bool admin,bool active)
    {
        var s=Service(admin,active);if(!active)await Assert.ThrowsAsync<UnauthorizedException>(()=>s.Service.GetAuditLogsAsync(new()));
        else await Assert.ThrowsAsync<ForbiddenException>(()=>s.Service.GetAuditLogsAsync(new()));
    }
    [Theory][InlineData("size")][InlineData("page")][InlineData("sort")][InlineData("user")][InlineData("keyword")][InlineData("date")][InlineData("maxdate")]
    public async Task Invalid_query_is_rejected_without_repository_call(string kind)
    {
        var s=Service();var q=kind switch{
            "size"=>new AuditLogQueryParams{PageSize=101},"page"=>new(){PageNumber=0},"sort"=>new(){SortDirection="Id;DROP"},
            "user"=>new(){UserId=0},"keyword"=>new(){Keyword=new('x',101)},"date"=>new(){FromDate=new(2026,12,12),ToDate=new(2026,12,10)},
            _=>new(){ToDate=DateOnly.MaxValue}};
        await Assert.ThrowsAsync<ValidationException>(()=>s.Service.GetAuditLogsAsync(q));
    }
    [Fact]public async Task Clinic_range_is_inclusive_days_converted_to_exclusive_utc_boundary_and_query_is_normalized()
    {
        var s=Service();s.Repo.Calls["SearchManagementAsync"]=a=>{
            var q=(AuditLogQueryParams)a[0]!;Assert.Equal("asc",q.SortDirection);Assert.Equal("User",q.EntityName);Assert.Equal("Admin",q.Keyword);
            Assert.Equal(DateTime.Parse("2026-12-09T17:00:00").Ticks,((DateTime)a[1]!).Ticks);Assert.Equal(DateTime.Parse("2026-12-12T17:00:00").Ticks,((DateTime)a[2]!).Ticks);
            return Task.FromResult(new PagedResult<AuditLogDto>([],(PaginationParams)a[3]!,0));};
        var page=await s.Service.GetAuditLogsAsync(new(){Keyword=" Admin ",EntityName=" User ",SortDirection="ASC",FromDate=new(2026,12,10),ToDate=new(2026,12,12)});
        Assert.Equal(20,page.PageSize);Assert.Empty(page.Items);
    }
    [Fact]public async Task Historical_detail_is_resanitized_without_updating_old_database_record()
    {
        var s=Service();var entry=new AuditLog{Id=9007199254740993,UserId=10,Action=AuditActions.Updated,EntityName="User",EntityId="10",
            OldValues="{\"PasswordHash\":\"SECRET\",\"IsActive\":true}",NewValues="{\"IsActive\":false}",HttpMethod="PATCH",CorrelationId=new('a',32),UserAgent="token=SECRET",RequestPath="/api/users/10?token=SECRET"};
        s.Repo.Calls["GetManagementDetailAsync"]=_=>Task.FromResult<AuditLogRow?>(new(entry,"Current name",true));
        var detail=await s.Service.GetAuditLogByIdAsync(entry.Id);
        Assert.Equal("9007199254740993",detail.Id);Assert.Contains("đã xóa",detail.ActorDisplayName);Assert.DoesNotContain("SECRET",JsonSerializer.Serialize(detail));
        Assert.Contains("SECRET",entry.OldValues);Assert.Null(detail.StatusCode);
    }
    [Fact]public async Task Missing_detail_has_specific_404()
    {
        var s=Service();s.Repo.Calls["GetManagementDetailAsync"]=_=>Task.FromResult<AuditLogRow?>(null);
        Assert.Equal("AUDIT_LOG_NOT_FOUND",(await Assert.ThrowsAsync<NotFoundException>(()=>s.Service.GetAuditLogByIdAsync(1))).ErrorCode);
    }
}
