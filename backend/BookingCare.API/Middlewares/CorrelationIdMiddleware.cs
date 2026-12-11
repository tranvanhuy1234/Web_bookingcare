using System.Diagnostics;
namespace BookingCare.API.Middlewares;
public sealed class CorrelationIdMiddleware(RequestDelegate next,ILogger<CorrelationIdMiddleware> logger)
{
    public const string Item="Audit.CorrelationId";
    public async Task InvokeAsync(HttpContext context)
    {
        // Client X-Correlation-ID is deliberately ignored. This is tracing, never authorization.
        var id=Activity.Current?.TraceId.ToString()??Guid.NewGuid().ToString("N");
        context.Items[Item]=id;context.Response.OnStarting(()=>{context.Response.Headers["X-Correlation-ID"]=id;return Task.CompletedTask;});
        using(logger.BeginScope(new Dictionary<string,object>{{"CorrelationId",id}}))await next(context);
    }
}
