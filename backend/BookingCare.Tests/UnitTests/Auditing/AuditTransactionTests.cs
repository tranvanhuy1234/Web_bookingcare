using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using BookingCare.Application.Constants;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Auditing;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Auditing;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Persistence;
using BookingCare.Infrastructure.Repositories;
using BookingCare.Tests.UnitTests.Schedules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
namespace BookingCare.Tests.UnitTests.Auditing;
// ADO connection and writes are memory fakes. No SQL engine, database creation, file, or network.
public sealed class AuditTransactionTests
{
    private sealed class Connection:DbConnection
    {
        ConnectionState state;public int Begins,Commits,Rollbacks;
        [AllowNull]public override string ConnectionString {get;set;}="Server=localhost;Database=MetadataOnly";
        public override string Database=>"MetadataOnly";public override string DataSource=>"memory-fake";public override string ServerVersion=>"16.0";
        public override ConnectionState State=>state;public override void Open()=>state=ConnectionState.Open;public override void Close()=>state=ConnectionState.Closed;
        public override void ChangeDatabase(string databaseName)=>throw new NotSupportedException();
        protected override DbCommand CreateDbCommand()=>throw new InvalidOperationException("No SQL commands allowed in this test.");
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel){Begins++;return new Transaction(this,isolationLevel);}
    }
    private sealed class Transaction(Connection c,IsolationLevel level):DbTransaction
    {
        protected override DbConnection DbConnection=>c;public override IsolationLevel IsolationLevel=>level;
        public override void Commit()=>c.Commits++;public override void Rollback()=>c.Rollbacks++;
    }
    private sealed class SimulatedSave(List<string> writes,bool failAudit):SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData e,InterceptionResult<int> result,CancellationToken ct=default)
        {
            var db=e.Context!;var changed=db.ChangeTracker.Entries().Where(x=>x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
            foreach(var entry in changed)
            {
                if(entry.Entity is AuditLog&&failAudit)throw new IOException("Synthetic audit persistence failure");
                writes.Add(entry.Entity is AuditLog?"audit":"business");
                foreach(var key in entry.Properties.Where(p=>p.Metadata.IsPrimaryKey()&&p.IsTemporary)){key.CurrentValue=key.Metadata.ClrType==typeof(long)?(object)9007199254740993L:77;key.IsTemporary=false;}
            }
            db.ChangeTracker.AcceptAllChanges();
            return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(changed.Count));
        }
    }
    private static (AppDbContext Db,UnitOfWork Work,Connection Connection,List<string> Writes,AuditEventBuffer Buffer) Setup(bool failAudit=false)
    {
        var connection=new Connection();var options=new AuditOptions();var buffer=new AuditEventBuffer(options);var collector=new AuditEntryCollector(buffer,options);var writes=new List<string>();
        var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).AddInterceptors(new BookingCare.Infrastructure.Data.Interceptors.AuditSaveChangesInterceptor(collector),new SimulatedSave(writes,failAudit)).Options);
        var writer=new AuditLogWriter(new AuditLogRepository(db),new SystemAuditContext(),new AuditDataSanitizer(options),options,new FixedClock(),buffer);
        return(db,new(db,collector,writer,options),connection,writes,buffer);
    }
    [Fact]public async Task Implicit_uow_save_wraps_business_and_audit_in_one_transaction()
    {
        var s=Setup();await using var db=s.Db;await using var work=s.Work;db.Add(new User());
        await work.SaveChangesAsync();
        Assert.Equal(new[]{"business","audit"},s.Writes);Assert.Equal(1,s.Connection.Begins);Assert.Equal(1,s.Connection.Commits);Assert.False(work.HasActiveTransaction);
        var audit=Assert.Single(db.ChangeTracker.Entries<AuditLog>());Assert.Equal("77",audit.Entity.EntityId);
    }
    [Fact]public async Task Existing_transaction_is_not_nested_or_committed_by_save_and_rollback_discards_success()
    {
        var s=Setup();await using var db=s.Db;await using var work=s.Work;await work.BeginTransactionAsync();db.Add(new User());await work.SaveChangesAsync();
        Assert.Equal(1,s.Connection.Begins);Assert.Equal(0,s.Connection.Commits);Assert.True(work.HasActiveTransaction);
        await work.RollbackTransactionAsync();Assert.Equal(1,s.Connection.Rollbacks);Assert.Empty(db.ChangeTracker.Entries());Assert.False(s.Buffer.HasRecorded(AuditActions.Created));Assert.True(work.RollbackConfirmed);
    }
    [Fact]public async Task Required_audit_failure_aborts_business_transaction_and_scope()
    {
        var s=Setup(true);await using var db=s.Db;await using var work=s.Work;db.Add(new User());
        await Assert.ThrowsAsync<IOException>(()=>work.SaveChangesAsync());Assert.Equal(0,s.Connection.Commits);Assert.Equal(1,s.Connection.Rollbacks);Assert.Empty(db.ChangeTracker.Entries());
        await Assert.ThrowsAsync<InvalidOperationException>(()=>work.SaveChangesAsync());
    }
    [Fact]public async Task Commit_flushes_explicit_session_event_without_business_write()
    {
        var s=Setup();await using var db=s.Db;await using var work=s.Work;await work.BeginTransactionAsync();
        s.Buffer.Stage(new(AuditActions.Logout,"Authentication","10",ActorUserId:10));await work.CommitTransactionAsync();
        Assert.Equal(new[]{"audit"},s.Writes);Assert.Equal(1,s.Connection.Commits);Assert.Equal(1,s.Connection.Begins);
    }
    [Fact]public async Task Commit_refuses_pending_business_changes_even_if_audit_is_waiting()
    {
        var s=Setup();await using var db=s.Db;await using var work=s.Work;await work.BeginTransactionAsync();db.Add(new User());
        s.Buffer.Stage(new(AuditActions.Logout,"Authentication","10"));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>work.CommitTransactionAsync());Assert.Empty(s.Writes);Assert.Equal(0,s.Connection.Commits);
    }
}
