using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class AuditLogRepository(AppDbContext context) : AppendRepository<AuditLog>(context), IAuditLogRepository
{
    private IQueryable<AuditLog> ManagementSource(AuditLogQueryParams q,DateTime? from,DateTime? to)
    {
        var rows=Context.AuditLogs.AsNoTracking();
        if(q.UserId.HasValue)rows=rows.Where(a=>a.UserId==q.UserId);
        if(q.Action is not null)rows=rows.Where(a=>a.Action==q.Action);
        if(q.EntityName is not null)rows=rows.Where(a=>a.EntityName==q.EntityName);
        if(q.EntityId is not null)rows=rows.Where(a=>a.EntityId==q.EntityId);
        if(q.CorrelationId is not null)rows=rows.Where(a=>a.CorrelationId==q.CorrelationId);
        if(q.IsSuccess.HasValue)rows=rows.Where(a=>a.IsSuccess==q.IsSuccess);
        if(from.HasValue)rows=rows.Where(a=>a.CreatedAt>=from);
        if(to.HasValue)rows=rows.Where(a=>a.CreatedAt<to);
        if(q.Keyword is {} key)rows=rows.Where(a=>a.User!=null&&a.User.FullName.Contains(key)||a.UserId!=null&&a.UserId.Value.ToString()==key||
            a.Action.Contains(key)||a.EntityName!=null&&a.EntityName.Contains(key)||a.EntityId!=null&&a.EntityId.Contains(key)||a.CorrelationId!=null&&a.CorrelationId.Contains(key));
        return rows;
    }
    public async Task<PagedResult<BookingCare.Application.DTOs.AuditLogs.AuditLogDto>> SearchManagementAsync(AuditLogQueryParams q,DateTime? fromUtc,DateTime? toUtc,PaginationParams pagination,CancellationToken ct=default)
    {
        var rows=ManagementSource(q,fromUtc,toUtc);
        var sorted=q.SortDirection=="asc"?rows.OrderBy(a=>a.CreatedAt).ThenBy(a=>a.Id):rows.OrderByDescending(a=>a.CreatedAt).ThenByDescending(a=>a.Id);
        var total=await rows.CountAsync(ct);
        var items=await sorted.Skip(pagination.Skip).Take(pagination.PageSize).Select(a=>new BookingCare.Application.DTOs.AuditLogs.AuditLogDto(a.Id.ToString(),a.UserId,
            a.UserId==null?(a.RequestPath==null?"Hệ thống / không xác định":"Chưa xác thực / không xác định"):a.User==null?"Người dùng không còn tồn tại":a.User.IsDeleted?"Người dùng đã xóa #"+a.UserId:a.User.FullName,
            a.Action,a.EntityName,a.EntityId,a.IsSuccess,a.HttpMethod,a.StatusCode,a.CorrelationId,a.CreatedAt)).ToListAsync(ct);
        return new(items,pagination,total);
    }
    private static readonly System.Linq.Expressions.Expression<Func<AuditLog,BookingCare.Application.DTOs.AuditLogs.AuditLogRow>> DetailProjection=
        a=>new(new AuditLog{Id=a.Id,UserId=a.UserId,Action=a.Action,EntityName=a.EntityName,EntityId=a.EntityId,
            OldValues=a.OldValues==null?null:a.OldValues.Length>16384?"{\"_omitted\":true}":a.OldValues,
            NewValues=a.NewValues==null?null:a.NewValues.Length>16384?"{\"_omitted\":true}":a.NewValues,
            IpAddress=a.IpAddress,UserAgent=a.UserAgent,RequestPath=a.RequestPath,HttpMethod=a.HttpMethod,StatusCode=a.StatusCode,
            IsSuccess=a.IsSuccess,CorrelationId=a.CorrelationId,CreatedAt=a.CreatedAt},a.User==null?null:a.User.FullName,a.User!=null&&a.User.IsDeleted);
    public Task<BookingCare.Application.DTOs.AuditLogs.AuditLogRow?> GetManagementDetailAsync(long id,CancellationToken ct=default)=>
        Context.AuditLogs.AsNoTracking().Where(a=>a.Id==id).Select(DetailProjection).SingleOrDefaultAsync(ct);
    public Task<PagedResult<AuditLog>> GetByCorrelationIdAsync(string correlationId,PaginationParams pagination,CancellationToken ct=default)=>
        SearchAsync(new(pagination,CorrelationId:correlationId),ct);
    public Task<PagedResult<AuditLog>> GetByUserIdAsync(int userId, PaginationParams pagination, CancellationToken cancellationToken = default) =>
        SearchAsync(new AuditLogQuery(pagination, UserId: userId), cancellationToken);
    public Task<PagedResult<AuditLog>> GetByEntityAsync(string entityName, string entityId, PaginationParams pagination, CancellationToken cancellationToken = default) =>
        SearchAsync(new AuditLogQuery(pagination, EntityName: entityName, EntityId: entityId), cancellationToken);
    public Task<PagedResult<AuditLog>> GetByDateRangeAsync(DateTime fromUtc, DateTime toUtc, PaginationParams pagination, CancellationToken cancellationToken = default) =>
        SearchAsync(new AuditLogQuery(pagination, FromUtc: fromUtc, ToUtc: toUtc), cancellationToken);

    public Task<PagedResult<AuditLog>> SearchAsync(AuditLogQuery query, CancellationToken cancellationToken = default)
    {
        QueryPaging.UtcRange(query.FromUtc, query.ToUtc);
        var logs = Context.AuditLogs.AsNoTracking();
        if (query.UserId.HasValue) logs = logs.Where(x => x.UserId == query.UserId);
        if (query.Action is not null) logs = logs.Where(x => x.Action == query.Action);
        if (query.EntityName is not null) logs = logs.Where(x => x.EntityName == query.EntityName);
        if (query.EntityId is not null) logs = logs.Where(x => x.EntityId == query.EntityId);
        if (query.FromUtc.HasValue) logs = logs.Where(x => x.CreatedAt >= query.FromUtc);
        if (query.ToUtc.HasValue) logs = logs.Where(x => x.CreatedAt < query.ToUtc);
        if (query.CorrelationId is not null) logs=logs.Where(x=>x.CorrelationId==query.CorrelationId);
        if (query.IsSuccess.HasValue) logs = logs.Where(x => x.IsSuccess == query.IsSuccess);
        return QueryPaging.PageAsync(logs.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id), query.Pagination, cancellationToken);
    }
}
