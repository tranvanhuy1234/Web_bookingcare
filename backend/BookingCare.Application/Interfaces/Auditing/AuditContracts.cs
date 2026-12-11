using BookingCare.Application.Models.Auditing;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Interfaces.Auditing;
public interface IAuditContextAccessor { AuditRequestContext Current {get;} }
public interface IAuditDataSanitizer
{
    string? Snapshot(string entityName,string? json);
    string? Text(string? value,int max);
    string? EntityId(string? value);
    string? CorrelationId(string? value);
    string? UserAgent(string? value);
    string? RequestPath(string? value);
}
public interface IAuditLogWriter
{
    void Stage(AuditEvent auditEvent);
    void Describe(object entity,string action);
    string? Description(object entity);
    bool HasPending {get;}
    bool HasRecorded(string action);
    Task FlushAsync(CancellationToken ct=default);
    void Discard();
    AuditLog Create(AuditEvent auditEvent);
}
public interface IAuditEventBuffer
{
    void Stage(AuditEvent entry);
    void Describe(object entity,string action);
    string? Description(object entity);
    bool HasPending {get;}
    bool HasRecorded(string action);
    IReadOnlyList<AuditEvent> Pending {get;}
    void Flushed();
    void Discard();
}
public interface IAuditEntryCollector
{
    bool HasPending {get;}
    void CompleteSave();
    void Discard();
}
public interface IAuditFailureStore { Task WriteAsync(AuditLog entry,CancellationToken ct=default); }
