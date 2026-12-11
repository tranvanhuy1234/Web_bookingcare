using Microsoft.AspNetCore.Http.Features;
namespace BookingCare.API.Realtime;
public sealed class NotificationHubSecurityMiddleware(RequestDelegate next,IConfiguration configuration)
{
    public const string HubPath="/hubs/notifications";
    public const string TokenItem="NotificationHubAccessToken";
    public static bool IsHubTransport(PathString path)=>path.Equals(new PathString(HubPath))||path.Equals(new PathString(HubPath+"/negotiate"))||path.Equals(new PathString("/hubs/chat"))||path.Equals(new PathString("/hubs/chat/negotiate"));
    public async Task InvokeAsync(HttpContext context)
    {
        if(IsHubTransport(context.Request.Path))
        {
            if(context.Request.Query.TryGetValue("access_token",out var token))
            {
                context.Items[TokenItem]=token.ToString();
                context.Request.QueryString=QueryString.Create(context.Request.Query.Where(p=>p.Key!="access_token"));
                if(context.Features.Get<IHttpRequestFeature>() is {} feature)
                    feature.RawTarget=context.Request.PathBase+context.Request.Path+context.Request.QueryString;
            }
            var origin=context.Request.Headers.Origin.ToString();
            var allowed=configuration.GetSection("Frontend:AllowedOrigins").Get<string[]>()??["http://localhost:5173"];
            if(!string.IsNullOrEmpty(origin)&&!allowed.Contains(origin,StringComparer.Ordinal))
            {context.Response.StatusCode=403;await context.Response.WriteAsJsonAsync(new{errorCode="HubOriginRejected",detail="Origin không được phép."});return;}
        }
        await next(context);
    }
}
