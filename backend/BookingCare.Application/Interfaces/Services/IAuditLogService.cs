using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.AuditLogs;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Interfaces.Services;
public interface IAuditLogService
{
    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(AuditLogQueryParams query,CancellationToken ct=default);
    Task<AuditLogDetailDto> GetAuditLogByIdAsync(long id,CancellationToken ct=default);
}
