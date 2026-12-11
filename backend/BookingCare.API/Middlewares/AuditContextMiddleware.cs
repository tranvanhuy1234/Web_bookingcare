using BookingCare.API.Services;
using BookingCare.Application.Constants;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Models.Auditing;
using BookingCare.Application.Options;
namespace BookingCare.API.Middlewares;
// Outside exception handling + authorization so final denied outcomes are visible even without controller execution.
public sealed class AuditContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context,AuditOptions options,IAuditLogWriter writer,IAuditFailureStore failures,
        IUnitOfWork work,AuditSecurityGate gate,ILogger<AuditContextMiddleware> logger)
    {
        await next(context);
        if(!options.Enabled)return;
        var status=context.Response.StatusCode;var path=context.Request.Path.Value??"";
        string? action=null,entity=null;
        if(options.AuditAuthenticationEvents&&context.Request.Method=="POST"&&status==401)
        {
            if(path=="/api/auth/login"){action=AuditActions.LoginFailed;entity="Authentication";}
            if(path=="/api/auth/refresh"&&!writer.HasRecorded(AuditActions.TokenReplay)){action=AuditActions.RefreshFailed;entity="Authentication";}
        }
        if(action is null&&options.AuditSecurityEvents)
        {
            if(status is 401 or 403&&path.StartsWith("/api/admin/",StringComparison.Ordinal)){action=AuditActions.AccessDenied;entity="Security";}
            else if(status is 403 or 404&&context.User.Identity?.IsAuthenticated==true&&
                (path.StartsWith("/api/chat/",StringComparison.Ordinal)||path.StartsWith("/api/patient/appointments/",StringComparison.Ordinal)||path.StartsWith("/api/doctor/appointments/",StringComparison.Ordinal)))
            {action=AuditActions.AccessDenied;entity="Security";}
            else if(status==409&&context.Request.Method is "POST" or "PUT" or "PATCH" or "DELETE"&&
                (path.StartsWith("/api/admin/",StringComparison.Ordinal)||path.StartsWith("/api/patient/appointments",StringComparison.Ordinal)||path.StartsWith("/api/doctor/appointments",StringComparison.Ordinal)))
            {action=AuditActions.BusinessRejected;entity="Security";}
        }
        if(action is null)return;
        var key=action+":"+(context.Connection.RemoteIpAddress?.ToString()??"unknown");
        if(!gate.Allow(key))return;
        try
        {
            // End/clear an abandoned business transaction first. Never save its tracker for a failure event.
            if(work.HasActiveTransaction)await work.RollbackTransactionAsync(CancellationToken.None);
            writer.Discard();
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(3));
            var entry=writer.Create(new AuditEvent(action,entity!,NewValues:"{\"Reason\":\"Rejected\"}",IsSuccess:false,
                Anonymous:entity=="Authentication",StatusCode:status));
            await failures.WriteAsync(entry,timeout.Token);
        }
        catch(Exception error){logger.LogError("Failure audit unavailable. FailureType={FailureType}; CorrelationId={CorrelationId}",error.GetType().Name,context.Items[CorrelationIdMiddleware.Item]);}
    }
}
