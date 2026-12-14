using BookingCare.Application.Constants;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Models.Auditing;
using BookingCare.Application.Options;
namespace BookingCare.Application.Services.Auditing;
// Request-local memory only. Keeping this separate avoids DbContext -> interceptor -> repository cycles.
public sealed class AuditEventBuffer(AuditOptions options):IAuditEventBuffer
{
    private readonly List<AuditEvent> pending=[];
    private readonly Dictionary<object,string> descriptions=new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<string> recorded=new(StringComparer.Ordinal);
    public bool HasPending=>pending.Count>0;
    public bool HasRecorded(string action)=>recorded.Contains(action);
    public void Describe(object entity,string action){if(!AuditActions.All.Contains(action))throw new ArgumentException("Unknown audit action.");descriptions[entity]=action;}
    public string? Description(object entity)=>descriptions.GetValueOrDefault(entity);
    public void Stage(AuditEvent e)
    {
        if(!options.Enabled||e.Action.StartsWith("Authentication.",StringComparison.Ordinal)&&!options.AuditAuthenticationEvents||e.Action.StartsWith("Security.",StringComparison.Ordinal)&&!options.AuditSecurityEvents)return;
        if(!AuditActions.All.Contains(e.Action))throw new ArgumentException("Unknown audit action.");
        if(pending.Count>=256)throw new InvalidOperationException("Audit operation limit exceeded.");
        pending.Add(e);
    }
    public IReadOnlyList<AuditEvent> Pending=>pending;
    public void Flushed(){foreach(var e in pending)recorded.Add(e.Action);pending.Clear();descriptions.Clear();}
    public void Discard(){pending.Clear();descriptions.Clear();recorded.Clear();}
}
