namespace BookingCare.Application.DTOs.AuditLogs;
public sealed record AuditLogDto(string Id,int? UserId,string ActorDisplayName,string Action,string? EntityName,string? EntityId,
    bool IsSuccess,string? HttpMethod,int? StatusCode,string? CorrelationId,DateTime CreatedAt);
public sealed record AuditLogDetailDto(string Id,int? UserId,string ActorDisplayName,string Action,string? EntityName,string? EntityId,
    string? OldValues,string? NewValues,string? IpAddress,string? UserAgent,string? RequestPath,string? HttpMethod,int? StatusCode,
    bool IsSuccess,string? CorrelationId,DateTime CreatedAt);
public sealed record AuditLogRow(BookingCare.Domain.Entities.AuditLog Entry,string? ActorName,bool ActorDeleted);
