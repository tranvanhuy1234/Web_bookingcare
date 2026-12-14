using System.Security.Claims;
using BookingCare.API.Middlewares;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Models.Auditing;
using Microsoft.AspNetCore.Routing;
namespace BookingCare.API.Services;
public sealed class AuditLogContextProvider(IHttpContextAccessor http):IAuditContextAccessor
{
    private readonly string systemCorrelation=Guid.NewGuid().ToString("N");
    public AuditRequestContext Current
    {
        get
        {
            var c=http.HttpContext;if(c is null)return new(null,null,null,null,null,systemCorrelation);
            int? user=c.User.Identity?.IsAuthenticated==true&&int.TryParse(c.User.FindFirstValue("sub"),out var id)&&id>0?id:null;
            return new(user,c.Connection.RemoteIpAddress?.ToString(),c.Request.Headers.UserAgent.ToString(),
                "/"+((c.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText??c.Request.Path.Value??"").TrimStart('/'),c.Request.Method,
                c.Items[CorrelationIdMiddleware.Item] as string??systemCorrelation);
        }
    }
}
