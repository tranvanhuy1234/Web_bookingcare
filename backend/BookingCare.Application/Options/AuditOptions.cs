namespace BookingCare.Application.Options;
public sealed class AuditOptions
{
    public bool Enabled {get;set;}=true;
    public bool AuditAuthenticationEvents {get;set;}=true;
    public bool AuditSecurityEvents {get;set;}=true;
    public bool IncludeIpAddress {get;set;}=true;
    public bool IncludeUserAgent {get;set;}=true;
    public int DefaultPageSize {get;set;}=20;
    public int MaxPageSize {get;set;}=100;
    public int MaxSnapshotBytes {get;set;}=16384;
    public bool IsValid()=>DefaultPageSize>0&&DefaultPageSize<=MaxPageSize&&MaxPageSize<=100&&MaxSnapshotBytes is >=128 and <=16384;
}
