using System.Data;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Options;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BookingCare.Infrastructure.Persistence;

/// <summary>Sở hữu transaction, không sở hữu DbContext do DI cấp.</summary>
public sealed class UnitOfWork(AppDbContext context,IAuditEntryCollector? auditEntries=null,IAuditLogWriter? audit=null,AuditOptions? auditOptions=null) : IUnitOfWork
{
    private IDbContextTransaction? _transaction;
    private bool _unusable;
    private bool _commitAttempted;
    public bool RollbackConfirmed {get;private set;}
    private bool _disposed;

    public bool HasActiveTransaction => _transaction is not null;

    private void EnsureUsable()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_unusable) throw new InvalidOperationException("Đơn vị công việc đã rollback/lỗi; hãy kết thúc scope và dùng scope mới.");
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        EnsureUsable();
        try
        {
            var ownTransaction=auditOptions?.Enabled==true&&_transaction is null;
            if(ownTransaction)await BeginTransactionAsync(cancellationToken:cancellationToken);
            var result=await context.SaveChangesAsync(cancellationToken);
            if(audit?.HasPending==true)
            {
                await audit.FlushAsync(cancellationToken);
                await context.SaveChangesAsync(cancellationToken); // AuditLog excluded by collector, no recursion.
            }
            if(ownTransaction)await CommitTransactionAsync(cancellationToken);
            return result;
        }
        catch (Exception original)
        {
            await AbortAsync(original);
            throw;
        }
    }

    public async Task BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default)
    {
        EnsureUsable();
        if (_transaction is not null || context.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Không hỗ trợ transaction lồng nhau hoặc transaction từ bên ngoài.");
        try
        {
            RollbackConfirmed=false;_commitAttempted=false;
            _transaction = await context.Database.BeginTransactionAsync(isolationLevel, cancellationToken);
        }
        catch (Exception original)
        {
            await AbortAsync(original);
            throw;
        }
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        EnsureUsable();
        var transaction = _transaction ?? throw new InvalidOperationException("Không có transaction đang hoạt động.");
        if(audit?.HasPending==true)
        {
            // Flush explicit audit events after set-based writes; never save pending business changes.
            if(context.ChangeTracker.HasChanges())throw new InvalidOperationException("Save business changes before Commit.");
            try { await audit.FlushAsync(cancellationToken);await context.SaveChangesAsync(cancellationToken); }
            catch(Exception original){await AbortAsync(original);throw;}
        }
        if (context.ChangeTracker.HasChanges())
            throw new InvalidOperationException("Còn thay đổi chưa lưu. Hãy gọi SaveChangesAsync trước Commit.");

        try
        {
            _commitAttempted=true;
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception original)
        {
            // Giữ lỗi gốc, cleanup vẫn chạy dù request đã hủy.
            await AbortAsync(original);
            throw;
        }
        _transaction = null;
        try { await transaction.DisposeAsync(); }
        catch { _unusable = true; throw; }
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        EnsureUsable();
        if (_transaction is null) throw new InvalidOperationException("Không có transaction đang hoạt động.");
        // Cleanup không bị cancellation cắt ngang; báo cancellation cho caller sau khi dọn xong.
        await AbortAsync(null);
        cancellationToken.ThrowIfCancellationRequested();
    }

    private async Task AbortAsync(Exception? original)
    {
        _unusable = true;
        auditEntries?.Discard();audit?.Discard();
        var transaction = _transaction;
        _transaction = null;
        var failures = new List<Exception>();
        try
        {
            if (transaction is not null)
                await transaction.RollbackAsync(CancellationToken.None);
        }
        catch (Exception cleanup) { failures.Add(cleanup); }
        finally
        {
            try
            {
                if (transaction is not null) await transaction.DisposeAsync();
            }
            catch (Exception cleanup) { failures.Add(cleanup); }
            // Entity có identity hoặc state sau SaveChanges không phản ánh DB sau rollback.
            context.ChangeTracker.Clear();context.AuditUnknownOriginals.Clear();
        }

        RollbackConfirmed=transaction is not null&&!_commitAttempted&&failures.Count==0;
        if (failures.Count == 0) return;
        var error = new AggregateException("Không xác định được kết quả rollback/cleanup; không tái sử dụng scope.", failures);
        if (original is not null) original.Data["UnitOfWork.CleanupFailure"] = error;
        else throw error;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        if (_transaction is not null) await AbortAsync(null);
    }
}
