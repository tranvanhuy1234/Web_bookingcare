using System.Data;
using System.Data.Common;
using System.Reflection;
using BookingCare.API.Controllers;
using BookingCare.API.Middlewares;
using BookingCare.API.Services;
using BookingCare.Application.Constants;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Models.Auditing;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Auditing;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Auditing;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories;
using BookingCare.Tests.UnitTests.Schedules;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
namespace BookingCare.Tests.UnitTests.Auditing;
public sealed class AuditPipelineTests
{
    [Theory][InlineData("/api/auth/login","POST",401,AuditActions.LoginFailed)]
    [InlineData("/api/auth/refresh","POST",401,AuditActions.RefreshFailed)]
    [InlineData("/api/admin/audit-logs","GET",403,AuditActions.AccessDenied)]
    [InlineData("/api/admin/users/10","PATCH",409,AuditActions.BusinessRejected)]
    public async Task Selected_failure_is_written_after_rollback_with_safe_actual_http_status(string path,string method,int status,string action)
    {
        var h=new DefaultHttpContext();h.Request.Path=path;h.Request.Method=method;h.Response.StatusCode=status;
        var buffer=new AuditEventBuffer(new());var writer=InterfaceFake.Create<IAuditLogWriter>(out var w);var ended=false;
        w.Calls["HasRecorded"]=_=>false;w.Calls["Discard"]=_=>{Assert.True(ended);return null;};
        w.Calls["Create"]=a=>{var e=(AuditEvent)a[0]!;Assert.Equal(action,e.Action);Assert.False(e.IsSuccess);Assert.Equal(status,e.StatusCode);return new AuditLog{Action=e.Action,IsSuccess=e.IsSuccess,StatusCode=e.StatusCode};};
        var work=InterfaceFake.Create<IUnitOfWork>(out var u);u.Calls["get_HasActiveTransaction"]=_=>true;u.Calls["RollbackTransactionAsync"]=_=>{ended=true;return Task.CompletedTask;};
        var store=InterfaceFake.Create<IAuditFailureStore>(out var f);AuditLog? saved=null;f.Calls["WriteAsync"]=a=>{Assert.True(ended);saved=(AuditLog)a[0]!;return Task.CompletedTask;};
        await new AuditContextMiddleware(_=>Task.CompletedTask).InvokeAsync(h,new(),writer,store,work,new(new FixedClock(),NullLogger<AuditSecurityGate>.Instance),NullLogger<AuditContextMiddleware>.Instance);
        Assert.NotNull(saved);
    }
    [Theory][InlineData("/api/doctors","GET",200)][InlineData("/health","GET",200)][InlineData("/swagger/index.html","GET",200)]
    [InlineData("/api/notifications/unread-count","GET",200)][InlineData("/hubs/chat","GET",401)][InlineData("/api/auth/csrf","GET",200)]
    [InlineData("/api/users","GET",400)][InlineData("/api/doctors/999","GET",404)]
    public async Task Ordinary_requests_and_noise_never_write_audit(string path,string method,int status)
    {
        var h=new DefaultHttpContext();h.Request.Path=path;h.Request.Method=method;h.Response.StatusCode=status;
        var w=InterfaceFake.Create<IAuditLogWriter>(out _);var f=InterfaceFake.Create<IAuditFailureStore>(out _);var u=InterfaceFake.Create<IUnitOfWork>(out _);
        await new AuditContextMiddleware(_=>Task.CompletedTask).InvokeAsync(h,new(),w,f,u,new(new FixedClock(),NullLogger<AuditSecurityGate>.Instance),NullLogger<AuditContextMiddleware>.Instance);
    }
    [Fact]public async Task Failure_store_failure_does_not_change_original_authentication_outcome()
    {
        var h=new DefaultHttpContext();h.Request.Path="/api/auth/login";h.Request.Method="POST";h.Response.StatusCode=401;
        var w=InterfaceFake.Create<IAuditLogWriter>(out var writer);writer.Calls["Discard"]=_=>null;writer.Calls["Create"]=_=>new AuditLog();
        var u=InterfaceFake.Create<IUnitOfWork>(out var work);work.Calls["get_HasActiveTransaction"]=_=>false;
        var f=InterfaceFake.Create<IAuditFailureStore>(out var fail);fail.Calls["WriteAsync"]=_=>throw new IOException("Synthetic failure");
        await new AuditContextMiddleware(_=>Task.CompletedTask).InvokeAsync(h,new(),w,f,u,new(new FixedClock(),NullLogger<AuditSecurityGate>.Instance),NullLogger<AuditContextMiddleware>.Instance);
        Assert.Equal(401,h.Response.StatusCode);
    }
    [Fact]public async Task Recorded_token_replay_is_not_duplicated_as_refresh_failure()
    {
        var h=new DefaultHttpContext();h.Request.Path="/api/auth/refresh";h.Request.Method="POST";h.Response.StatusCode=401;
        var w=InterfaceFake.Create<IAuditLogWriter>(out var writer);writer.Calls["HasRecorded"]=_=>true;
        var f=InterfaceFake.Create<IAuditFailureStore>(out _);var u=InterfaceFake.Create<IUnitOfWork>(out _);
        await new AuditContextMiddleware(_=>Task.CompletedTask).InvokeAsync(h,new(),w,f,u,new(new FixedClock(),NullLogger<AuditSecurityGate>.Instance),NullLogger<AuditContextMiddleware>.Instance);
    }
    [Fact]public void Context_actor_requires_authenticated_principal_and_never_trusts_forwarded_ip_header()
    {
        var h=new DefaultHttpContext();h.Connection.RemoteIpAddress=System.Net.IPAddress.Loopback;h.Request.Headers["X-Forwarded-For"]="203.0.113.77";
        h.User=new(new System.Security.Claims.ClaimsIdentity(new[]{new System.Security.Claims.Claim("sub","30")}));
        var accessor=new AuditLogContextProvider(new HttpContextAccessor{HttpContext=h});Assert.Null(accessor.Current.UserId);Assert.Equal("127.0.0.1",accessor.Current.IpAddress);
        h.User=new(new System.Security.Claims.ClaimsIdentity(new[]{new System.Security.Claims.Claim("sub","30")},"Bearer"));
        Assert.Equal(30,accessor.Current.UserId);Assert.Equal(32,accessor.Current.CorrelationId.Length);
        h.SetEndpoint(new Microsoft.AspNetCore.Routing.RouteEndpoint(_=>Task.CompletedTask,Microsoft.AspNetCore.Routing.Patterns.RoutePatternFactory.Parse("api/admin/users/{id:int}"),0,new EndpointMetadataCollection(),"test"));
        Assert.StartsWith("/api/admin/users/",accessor.Current.RequestPath);
        Assert.NotNull(new AuditDataSanitizer(new()).RequestPath(accessor.Current.RequestPath));
    }
    [Fact]public void Flood_limit_is_bounded_and_resets_with_clock()
    {
        var clock=new FixedClock();var gate=new AuditSecurityGate(clock,NullLogger<AuditSecurityGate>.Instance);
        for(var i=0;i<10;i++)Assert.True(gate.Allow("ip"));Assert.False(gate.Allow("ip"));
        clock.Value=clock.Value.AddMinutes(1);Assert.True(gate.Allow("ip"));
    }
    [Fact]public async Task Correlation_ignores_untrusted_client_header_and_exists_before_downstream()
    {
        var h=new DefaultHttpContext();h.Request.Headers["X-Correlation-ID"]="injected\r\nvalue";
        await new CorrelationIdMiddleware(c=>{var id=Assert.IsType<string>(c.Items[CorrelationIdMiddleware.Item]);Assert.Equal(32,id.Length);Assert.All(id,ch=>Assert.True(Uri.IsHexDigit(ch)));return Task.CompletedTask;},NullLogger<CorrelationIdMiddleware>.Instance).InvokeAsync(h);
    }
    [Fact]public void Audit_controller_exposes_exactly_two_read_operations()
    {
        var methods=typeof(AuditLogsController).GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly);
        Assert.Equal(2,methods.Length);Assert.All(methods,m=>Assert.NotNull(m.GetCustomAttribute<HttpGetAttribute>()));
        Assert.Equal("AdminOnly",typeof(AuditLogsController).GetCustomAttribute<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()!.Policy);
    }
    [Fact]public void Detail_projection_bounds_historical_snapshots_in_sql_before_loading()
    {
        using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=localhost;Database=MetadataOnly;Integrated Security=True;TrustServerCertificate=True;").Options);
        var projection=(System.Linq.Expressions.Expression<Func<AuditLog,BookingCare.Application.DTOs.AuditLogs.AuditLogRow>>)typeof(AuditLogRepository).GetField("DetailProjection",BindingFlags.NonPublic|BindingFlags.Static)!.GetValue(null)!;
        var sql=db.AuditLogs.Where(a=>a.Id==9007199254740993).Select(projection).ToQueryString();
        Assert.Contains("CASE",sql);Assert.Contains("16384",sql);Assert.Contains("LEN(",sql);Assert.Equal(ConnectionState.Closed,db.Database.GetDbConnection().State);
    }
    [Fact]public void Filtering_search_and_sort_translate_to_parameterized_sql_without_connection()
    {
        using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=localhost;Database=MetadataOnly;Integrated Security=True;TrustServerCertificate=True;").Options);
        var repo=new AuditLogRepository(db);
        var q=new BookingCare.Application.Models.Queries.AuditLogQueryParams{Keyword="selected",UserId=30,Action=AuditActions.Updated,EntityName="User",EntityId="10",CorrelationId=new('a',32),IsSuccess=false};
        var source=(IQueryable<AuditLog>)typeof(AuditLogRepository).GetMethod("ManagementSource",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(repo,[q,new DateTime(2026,12,10),new DateTime(2026,12,11)])!;
        var sql=source.OrderByDescending(a=>a.CreatedAt).ThenByDescending(a=>a.Id).Skip(20).Take(20).Select(a=>new{a.Id,a.Action,a.EntityId,Name=a.User==null?null:a.User.FullName}).ToQueryString();
        Assert.Contains("OFFSET",sql);Assert.Contains("CorrelationId",sql);Assert.Contains("LEFT JOIN",sql);Assert.DoesNotContain("[OldValues]",sql);Assert.DoesNotContain("[NewValues]",sql);
        Assert.Equal(ConnectionState.Closed,db.Database.GetDbConnection().State);
        Assert.Empty(db.Model.FindEntityType(typeof(AuditLog))!.GetDeclaredQueryFilters());
    }
}
