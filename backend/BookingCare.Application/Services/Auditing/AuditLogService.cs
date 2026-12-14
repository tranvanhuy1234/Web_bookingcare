using System.Globalization;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.AuditLogs;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Users;
namespace BookingCare.Application.Services.Auditing;
public sealed class AuditLogService(IAuditLogRepository logs,UserManagementGuard guard,IAuditDataSanitizer sanitizer,AuditOptions options):IAuditLogService
{
    private static string? Clean(string? value)=>string.IsNullOrWhiteSpace(value)?null:value.Trim();
    private static ValidationException Bad(string code="INVALID_AUDIT_QUERY")=>new("Bộ lọc nhật ký không hợp lệ.",code);
    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(AuditLogQueryParams query,CancellationToken ct=default)
    {
        await guard.AdminAsync(ct);
        if(query.UserId<=0||new[]{query.Keyword,query.Action,query.EntityName,query.EntityId,query.CorrelationId}.Any(s=>s?.Length>100||s?.Any(char.IsControl)==true))throw Bad();
        var direction=query.SortDirection?.ToLowerInvariant();if(direction is not ("asc" or "desc"))throw Bad("INVALID_SORT_DIRECTION");
        var pageSize=query.PageSize??options.DefaultPageSize;
        if(pageSize<1||pageSize>options.MaxPageSize)throw Bad("INVALID_PAGE_SIZE");
        PaginationParams pagination;try{pagination=new(query.PageNumber,pageSize);}catch(ArgumentOutOfRangeException){throw Bad();}
        if(query.FromDate==DateOnly.MinValue||query.ToDate==DateOnly.MaxValue||query.FromDate>query.ToDate)throw Bad("INVALID_DATE_RANGE");
        // Clinic civil-day range is UTC+7, independent of host timezone. Vietnam has no DST.
        DateTime? Utc(DateOnly? d)=>d.HasValue?DateTime.SpecifyKind(d.Value.ToDateTime(TimeOnly.MinValue),DateTimeKind.Utc).AddHours(-7):null;
        var from=Utc(query.FromDate);var to=Utc(query.ToDate?.AddDays(1));
        var q=query with{Keyword=Clean(query.Keyword),Action=Clean(query.Action),EntityName=Clean(query.EntityName),EntityId=Clean(query.EntityId),CorrelationId=Clean(query.CorrelationId),SortDirection=direction};
        var page=await logs.SearchManagementAsync(q,from,to,pagination,ct);
        return new(page.Items.Select(Safe).ToList(),pagination,page.TotalCount);
    }
    private AuditLogDto Safe(AuditLogDto row)=>row with{
        ActorDisplayName=sanitizer.Text(row.ActorDisplayName,100)??"Không xác định",
        Action=AuditActions.All.Contains(row.Action)?row.Action:"Historical.Unknown",
        EntityName=row.EntityName is {} n&&(AuditFieldPolicy.Models.ContainsKey(n)||n is "Authentication" or "Security")?n:null,
        StatusCode=row.StatusCode is >=100 and <=599?row.StatusCode:null,EntityId=sanitizer.EntityId(row.EntityId),HttpMethod=Method(row.HttpMethod),CorrelationId=Correlation(row.CorrelationId)};
    private static string? Method(string? method)=>new[]{"GET","POST","PUT","PATCH","DELETE","HEAD","OPTIONS"}.Contains(method)?method:null;
    private static string? Correlation(string? id)=>id is not null&&System.Text.RegularExpressions.Regex.IsMatch(id,"^[a-fA-F0-9]{32}$")?id:null;
    public async Task<AuditLogDetailDto> GetAuditLogByIdAsync(long id,CancellationToken ct=default)
    {
        await guard.AdminAsync(ct);if(id<=0)throw Bad();
        var row=await logs.GetManagementDetailAsync(id,ct)??throw new NotFoundException("Không tìm thấy nhật ký.","AUDIT_LOG_NOT_FOUND");
        var a=row.Entry;
        var actor=a.UserId.HasValue?row.ActorDeleted?"Người dùng đã xóa #"+a.UserId:row.ActorName??"Người dùng không còn tồn tại":
            a.RequestPath is null?"Hệ thống / không xác định":"Chưa xác thực / không xác định";
        var safe=Safe(new(a.Id.ToString(CultureInfo.InvariantCulture),a.UserId,actor,a.Action,a.EntityName,a.EntityId,a.IsSuccess,a.HttpMethod,a.StatusCode,a.CorrelationId,a.CreatedAt));
        return new(safe.Id,safe.UserId,safe.ActorDisplayName,safe.Action,safe.EntityName,safe.EntityId,
            sanitizer.Snapshot(safe.EntityName??"",a.OldValues),sanitizer.Snapshot(safe.EntityName??"",a.NewValues),
            System.Net.IPAddress.TryParse(a.IpAddress,out var ip)?ip.ToString():null,sanitizer.UserAgent(a.UserAgent),sanitizer.RequestPath(a.RequestPath),
            safe.HttpMethod,safe.StatusCode,safe.IsSuccess,safe.CorrelationId,safe.CreatedAt);
    }
}
