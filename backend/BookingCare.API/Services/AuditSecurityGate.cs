namespace BookingCare.API.Services;
// A bounded flood guard, independent of business-event auditing. Never silently drops selected events.
public sealed class AuditSecurityGate(TimeProvider time,ILogger<AuditSecurityGate> logger)
{
    private readonly object gate=new();private readonly Dictionary<string,int> counts=new();
    private DateTime window;private int total,suppressed;
    public bool Allow(string key)
    {
        lock(gate)
        {
            var now=time.GetUtcNow().UtcDateTime;
            if(now-window>=TimeSpan.FromMinutes(1)){if(suppressed>0)logger.LogWarning("Audit security flood window ended. SuppressedCount={SuppressedCount}",suppressed);counts.Clear();total=0;suppressed=0;window=now;}
            var count=counts.GetValueOrDefault(key);
            if(total>=200||count>=10||!counts.ContainsKey(key)&&counts.Count>=2048)
            {suppressed++;if((suppressed&(suppressed-1))==0)logger.LogWarning("Audit security flood limit reached. SuppressedCount={SuppressedCount}",suppressed);return false;}
            total++;counts[key]=count+1;return true;
        }
    }
}
