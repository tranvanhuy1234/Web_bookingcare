namespace BookingCare.Application.Models.Auditing;
public sealed record AuditRequestContext(int? UserId,string? IpAddress,string? UserAgent,string? RequestPath,string? HttpMethod,string CorrelationId);
public sealed record AuditEvent(string Action,string EntityName,string? EntityId=null,string? OldValues=null,string? NewValues=null,
    bool IsSuccess=true,int? ActorUserId=null,bool Anonymous=false,int? StatusCode=null)
{
    public Func<string?>? ResolveEntityId {get;init;}
    public Func<int?>? ResolveActor {get;init;}
}
