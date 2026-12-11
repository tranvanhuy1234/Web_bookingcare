using System.Data.Common;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Data.Interceptors;
using BookingCare.Infrastructure.Persistence;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BookingCare.Tests.IntegrationTests.Persistence;

[Collection("SqlServer")]
public sealed class UnitOfWorkCleanupTests(SqlServerFixture fixture)
{
    private sealed class SaveFailure(Exception original) : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
            throw original;
    }

    private sealed class RollbackFailure : DbTransactionInterceptor
    {
        public override ValueTask<InterceptionResult> TransactionRollingBackAsync(
            DbTransaction transaction, TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Simulated rollback failure");
    }

    private AppDbContext ContextWith(params IInterceptor[] interceptors)
    {
        using var connectionSource = fixture.CreateContext();
        return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionSource.Database.GetConnectionString())
            .AddInterceptors(new AuditableEntityInterceptor()).AddInterceptors(interceptors).Options);
    }

    [SqlServerFact]
    public async Task CleanupFailureDoesNotMaskTheOriginalSaveException()
    {
        var original = new InvalidOperationException("Simulated original failure");
        await using var db = ContextWith(new SaveFailure(original), new RollbackFailure());
        await using var unit = new UnitOfWork(db);
        await unit.BeginTransactionAsync();
        db.Add(new User { FullName = "Synthetic", Email = "test@example.invalid", NormalizedEmail = Guid.NewGuid().ToString("N"), PasswordHash = "synthetic" });
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => unit.SaveChangesAsync());
        Assert.Same(original, thrown);
        Assert.IsType<AggregateException>(thrown.Data["UnitOfWork.CleanupFailure"]);
        Assert.False(unit.HasActiveTransaction);
        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
        await Assert.ThrowsAsync<InvalidOperationException>(() => unit.SaveChangesAsync());
    }

    [SqlServerFact]
    public async Task RollbackCleanupFailureIsReportedInsteadOfPretendingSuccess()
    {
        await using var db = ContextWith(new RollbackFailure());
        await using var unit = new UnitOfWork(db);
        await unit.BeginTransactionAsync();
        await Assert.ThrowsAsync<AggregateException>(() => unit.RollbackTransactionAsync());
        Assert.False(unit.HasActiveTransaction);
        Assert.Null(db.Database.CurrentTransaction);
        await Assert.ThrowsAsync<InvalidOperationException>(() => unit.BeginTransactionAsync());
    }
}
