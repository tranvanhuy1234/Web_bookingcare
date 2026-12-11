using BookingCare.Infrastructure.Auditing;
using Microsoft.EntityFrameworkCore.Diagnostics;
namespace BookingCare.Infrastructure.Data.Interceptors;
public sealed class AuditSaveChangesInterceptor(AuditEntryCollector collector):SaveChangesInterceptor
{
    private void Capture(Microsoft.EntityFrameworkCore.DbContext? db)
    {
        if(db is null)return;
        collector.Capture(db);
        if(collector.HasPending&&db.Database.CurrentTransaction is null){collector.Discard();throw new InvalidOperationException("Audited writes require the UnitOfWork transaction.");}
    }
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData,InterceptionResult<int> result)
    {Capture(eventData.Context);return result;}
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,InterceptionResult<int> result,CancellationToken cancellationToken=default)
    {Capture(eventData.Context);return ValueTask.FromResult(result);}
    public override int SavedChanges(SaveChangesCompletedEventData eventData,int result){collector.CompleteSave();return result;}
    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData,int result,CancellationToken cancellationToken=default)
    {collector.CompleteSave();return ValueTask.FromResult(result);}
    public override void SaveChangesFailed(DbContextErrorEventData eventData)=>collector.Discard();
    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData,CancellationToken cancellationToken=default){collector.Discard();return Task.CompletedTask;}
}
