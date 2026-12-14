using BookingCare.Application.Constants;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Auditing;
using BookingCare.Application.Options;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Auditing;
public sealed class AuditLogWriter(IAuditLogRepository repository,IAuditContextAccessor context,IAuditDataSanitizer sanitizer,AuditOptions options,TimeProvider time,IAuditEventBuffer buffer):IAuditLogWriter
{
    public bool HasPending=>buffer.HasPending;
    public bool HasRecorded(string action)=>buffer.HasRecorded(action);
    public void Describe(object entity,string action)=>buffer.Describe(entity,action);
    public string? Description(object entity)=>buffer.Description(entity);
    public void Stage(AuditEvent e)=>buffer.Stage(e);
    public AuditLog Create(AuditEvent e)
    {
        if(!AuditActions.All.Contains(e.Action))throw new ArgumentException("Unknown audit action.");
        var c=context.Current;
        var id=e.ResolveEntityId?.Invoke()??e.EntityId;
        return new(){UserId=e.Anonymous?null:e.ResolveActor?.Invoke()??e.ActorUserId??c.UserId,Action=e.Action,
            EntityName=AuditFieldPolicy.Models.ContainsKey(e.EntityName)||e.EntityName is "Authentication" or "Security"?e.EntityName:"Security",
            EntityId=sanitizer.EntityId(id),OldValues=sanitizer.Snapshot(e.EntityName,e.OldValues),NewValues=sanitizer.Snapshot(e.EntityName,e.NewValues),
            IsSuccess=e.IsSuccess,StatusCode=e.StatusCode,CreatedAt=time.GetUtcNow().UtcDateTime,CorrelationId=sanitizer.CorrelationId(c.CorrelationId),
            IpAddress=options.IncludeIpAddress&&System.Net.IPAddress.TryParse(c.IpAddress,out var ip)?ip.ToString():null,
            UserAgent=options.IncludeUserAgent?sanitizer.UserAgent(c.UserAgent):null,RequestPath=sanitizer.RequestPath(c.RequestPath),HttpMethod=new[]{"GET","POST","PUT","PATCH","DELETE","OPTIONS","HEAD"}.Contains(c.HttpMethod)?c.HttpMethod:null};
    }
    // Owner (UnitOfWork) supplies the active transaction; this writer never SaveChanges/commits.
    public async Task FlushAsync(CancellationToken ct=default)
    {
        var entries=buffer.Pending.Select(Create).ToList();
        foreach(var row in entries)await repository.AddAsync(row,ct);
        buffer.Flushed();
    }
    public void Discard()=>buffer.Discard();
}
