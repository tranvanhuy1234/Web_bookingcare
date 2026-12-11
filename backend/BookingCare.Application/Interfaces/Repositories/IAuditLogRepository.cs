using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IAuditLogRepository : IAddRepository<AuditLog>
{
    Task<PagedResult<BookingCare.Application.DTOs.AuditLogs.AuditLogDto>> SearchManagementAsync(AuditLogQueryParams query,DateTime? fromUtc,DateTime? toUtc,PaginationParams pagination,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.AuditLogs.AuditLogRow?> GetManagementDetailAsync(long id,CancellationToken ct=default);
    Task<PagedResult<AuditLog>> GetByCorrelationIdAsync(string correlationId,PaginationParams pagination,CancellationToken ct=default);
    Task<PagedResult<AuditLog>> GetByUserIdAsync(int userId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<PagedResult<AuditLog>> GetByEntityAsync(string entityName, string entityId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<PagedResult<AuditLog>> GetByDateRangeAsync(DateTime fromUtc, DateTime toUtc, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<PagedResult<AuditLog>> SearchAsync(AuditLogQuery query, CancellationToken cancellationToken = default);
}
