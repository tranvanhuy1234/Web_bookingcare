using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Options;
namespace BookingCare.Application.Services.Auditing;
public sealed class AuditDataSanitizer(AuditOptions options):IAuditDataSanitizer
{
    public string? Text(string? value,int max)=>value is null?null:new string(value.Where(c=>!char.IsControl(c)).Take(max).ToArray());
    public string? EntityId(string? value)
    {
        if(value is null||value.Length>100)return null;
        if(Regex.IsMatch(value,@"^[1-9][0-9]{0,18}$")&&long.TryParse(value,out _))return value;
        return Regex.IsMatch(value,@"^(UserId|RoleId|DoctorId|SpecialtyId):[1-9][0-9]{0,9}(\|(UserId|RoleId|DoctorId|SpecialtyId):[1-9][0-9]{0,9})+$")?value:null;
    }
    public string? CorrelationId(string? value)=>value is not null&&Regex.IsMatch(value,"^[a-fA-F0-9]{32}$")?value:null;
    public string? UserAgent(string? value)
    {
        if(value is null)return null;
        var text=Text(value,500)!;
        // UserAgent is untrusted and can carry arbitrary secrets. Keep known product/version tokens only.
        var products=Regex.Matches(text,@"\b(Mozilla|Chrome|Chromium|Firefox|Safari|Version|Edg|Edge|OPR|Opera|curl|PostmanRuntime|okhttp)/[0-9]+(?:\.[0-9]+){0,4}\b",
            RegexOptions.CultureInvariant|RegexOptions.IgnoreCase).Select(m=>m.Value).Distinct().Take(8).ToArray();
        return products.Length==0?"[unrecognized user agent]":string.Join(" ",products);
    }
    public string? RequestPath(string? value)
    {
        if(value is null||!value.StartsWith('/'))return null;
        var path=value.Split('?','#')[0];
        var safe=new HashSet<string>("api admin auth patient doctor chat conversations messages attachment appointments schedules slots users roles specialties doctors patients reviews notifications audit-logs login logout logout-all refresh register forgot-password reset-password change-password sessions me profile activate deactivate restore block unblock confirm reject cancel complete no-show reschedule approve hide publish reply unread-count read mute unmute archive unarchive eligibility".Split(' '));
        return Text(string.Join('/',path.Split('/').Select(p=>p.Length==0||safe.Contains(p)||Regex.IsMatch(p,@"^[0-9]+$")?p:"{value}")),500);
    }
    public string? Snapshot(string entityName,string? json)
    {
        if(json is null)return null;
        if(Encoding.UTF8.GetByteCount(json)>options.MaxSnapshotBytes)return "{\"_omitted\":true}";
        try
        {
            using var doc=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=4});
            if(doc.RootElement.ValueKind!=JsonValueKind.Object)return "{\"_omitted\":true}";
            var values=new SortedDictionary<string,object?>(StringComparer.Ordinal);
            var type=AuditFieldPolicy.Models.GetValueOrDefault(entityName);
            foreach(var p in doc.RootElement.EnumerateObject())
            {
                if(p.Name=="SlotCount"&&entityName=="DoctorSchedule"&&p.Value.ValueKind==JsonValueKind.Number&&p.Value.TryGetInt32(out var count)&&count is >=0 and <=96){values[p.Name]=count;continue;}
                if(p.Name=="_omitted"&&p.Value.ValueKind==JsonValueKind.True){values[p.Name]=true;continue;}
                if(p.Name=="ChangedFields"&&p.Value.ValueKind==JsonValueKind.Array)
                {values[p.Name]=p.Value.EnumerateArray().Where(e=>e.ValueKind==JsonValueKind.String).Select(e=>e.GetString()!).Where(AuditFieldPolicy.NamesOnly(entityName).Contains).Distinct().Take(12).ToArray();continue;}
                if(p.Name=="OriginalUnavailable"&&p.Value.ValueKind==JsonValueKind.True){values[p.Name]=true;continue;}
                if(p.Name=="Reason"&&entityName is "Authentication" or "Security"&&p.Value.ValueKind==JsonValueKind.String&&
                    new[]{"Rejected","ResourceUnavailable","TokenReplay","AccessDenied"}.Contains(p.Value.GetString())){values[p.Name]=p.Value.GetString();continue;}
                if(type is null||!AuditFieldPolicy.For(entityName).Contains(p.Name))continue;
                var property=type.GetProperty(p.Name);if(property is null)continue;
                var target=Nullable.GetUnderlyingType(property.PropertyType)??property.PropertyType;object? value=null;var valid=false;
                if(p.Value.ValueKind==JsonValueKind.Null){valid=true;}
                else if(target==typeof(bool)&&p.Value.ValueKind is JsonValueKind.True or JsonValueKind.False){value=p.Value.GetBoolean();valid=true;}
                else if(target.IsEnum&&p.Value.ValueKind==JsonValueKind.String&&Enum.TryParse(target,p.Value.GetString(),false,out var e)&&Enum.IsDefined(target,e!)){value=e!.ToString();valid=true;}
                else if((target==typeof(int)||target==typeof(long)||target==typeof(decimal))&&p.Value.ValueKind==JsonValueKind.Number&&p.Value.TryGetDecimal(out var n)&&n>=-1000000000000m&&n<=1000000000000m){value=n;valid=true;}
                else if(target==typeof(string)&&p.Value.ValueKind==JsonValueKind.String){value=Text(p.Value.GetString(),100);valid=true;}
                else if(p.Value.ValueKind==JsonValueKind.String)
                {
                    var raw=p.Value.GetString();
                    if(target==typeof(DateTime)&&DateTime.TryParse(raw,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var dt)){value=dt.ToString("O",CultureInfo.InvariantCulture);valid=true;}
                    if(target==typeof(DateOnly)&&DateOnly.TryParseExact(raw,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var d)){value=d.ToString("yyyy-MM-dd");valid=true;}
                    if(target==typeof(TimeOnly)&&TimeOnly.TryParse(raw,CultureInfo.InvariantCulture,out var t)){value=t.ToString("HH:mm:ss",CultureInfo.InvariantCulture);valid=true;}
                }
                if(valid)values[p.Name]=value;
            }
            var result=JsonSerializer.Serialize(values);
            return Encoding.UTF8.GetByteCount(result)>options.MaxSnapshotBytes?"{\"_omitted\":true}":result;
        }
        catch(JsonException){return "{\"_omitted\":true}";}
    }
}
