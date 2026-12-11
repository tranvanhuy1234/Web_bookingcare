using System.Data;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure;
using BookingCare.Infrastructure.Persistence;
using BookingCare.Infrastructure.Repositories;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BookingCare.Tests.IntegrationTests.Persistence;

[Collection("SqlServer")]
public sealed class UnitOfWorkTests(SqlServerFixture fixture)
{
    private static User NewUser() => new()
    {
        FullName = "Synthetic UoW", Email = "test@example.invalid",
        NormalizedEmail = Guid.NewGuid().ToString("N"), PasswordHash = "synthetic-not-a-password"
    };

    [SqlServerFact]
    public async Task OneSavePersistsChangesFromMultipleRepositoriesInSameScope()
    {
        await using var connectionSource = fixture.CreateContext();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connectionSource.Database.GetConnectionString()
        }).Build();
        await using var provider = new ServiceCollection().AddInfrastructure(configuration)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        await using var scope = provider.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var specialties = scope.ServiceProvider.GetRequiredService<ISpecialtyRepository>();
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var user = NewUser();
        var specialty = new Specialty { Name = Guid.NewGuid().ToString("N"), Slug = Guid.NewGuid().ToString("N") };
        await users.AddAsync(user);
        await specialties.AddAsync(specialty);
        await using var verify = fixture.CreateContext();
        Assert.False(await verify.Users.AnyAsync(x => x.NormalizedEmail == user.NormalizedEmail));
        Assert.False(await verify.Specialties.AnyAsync(x => x.Slug == specialty.Slug));
        Assert.Equal(2, await unit.SaveChangesAsync());
        Assert.True(await verify.Users.AnyAsync(x => x.Id == user.Id));
        Assert.True(await verify.Specialties.AnyAsync(x => x.Id == specialty.Id));
    }

    [SqlServerFact]
    public async Task ExplicitCommitRequiresSaveAndIsVisibleFromIndependentContext()
    {
        await using var db = fixture.CreateContext();
        await using var unit = new UnitOfWork(db);
        await unit.BeginTransactionAsync();
        Assert.True(unit.HasActiveTransaction);
        var user = NewUser();
        await new UserRepository(db).AddAsync(user);
        await Assert.ThrowsAsync<InvalidOperationException>(() => unit.CommitTransactionAsync());
        Assert.True(unit.HasActiveTransaction);
        await unit.SaveChangesAsync();
        await using var verify = fixture.CreateContext();
        Assert.False(await verify.Users.AnyAsync(x => x.NormalizedEmail == user.NormalizedEmail));
        await unit.CommitTransactionAsync();
        Assert.False(unit.HasActiveTransaction);
        Assert.Null(db.Database.CurrentTransaction);
        Assert.True(await verify.Users.AnyAsync(x => x.Id == user.Id));
    }

    [SqlServerFact]
    public async Task RollbackAfterSaveClearsTrackerAndCannotBeSavedAgain()
    {
        await using var db = fixture.CreateContext();
        await using var unit = new UnitOfWork(db);
        var user = NewUser();
        await unit.BeginTransactionAsync();
        await new UserRepository(db).AddAsync(user);
        await unit.SaveChangesAsync();
        await unit.RollbackTransactionAsync();
        Assert.False(unit.HasActiveTransaction);
        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
        await Assert.ThrowsAsync<InvalidOperationException>(() => unit.SaveChangesAsync());
        Assert.Equal(0, await db.SaveChangesAsync());
        await using var verify = fixture.CreateContext();
        Assert.False(await verify.Users.AnyAsync(x => x.NormalizedEmail == user.NormalizedEmail));
    }

    [SqlServerTheory]
    [InlineData(IsolationLevel.ReadCommitted)]
    [InlineData(IsolationLevel.Serializable)]
    public async Task IsolationIsExplicitAndNestedTransactionsAreRejected(IsolationLevel isolation)
    {
        await using var db = fixture.CreateContext();
        await using var unit = new UnitOfWork(db);
        await unit.BeginTransactionAsync(isolation);
        Assert.Equal(isolation, db.Database.CurrentTransaction!.GetDbTransaction().IsolationLevel);
        await Assert.ThrowsAsync<InvalidOperationException>(() => unit.BeginTransactionAsync());
        Assert.True(unit.HasActiveTransaction);
        await unit.RollbackTransactionAsync();
    }

    [SqlServerFact]
    public async Task CommitAndRollbackWithoutTransactionAreRejected()
    {
        await using var db = fixture.CreateContext();
        await using var unit = new UnitOfWork(db);
        await Assert.ThrowsAsync<InvalidOperationException>(() => unit.CommitTransactionAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => unit.RollbackTransactionAsync());
        Assert.False(unit.HasActiveTransaction);
    }

    [SqlServerFact]
    public async Task DisposeRollsBackAndReleasesTransactionWithoutDisposingContext()
    {
        await using var db = fixture.CreateContext();
        var unit = new UnitOfWork(db);
        var user = NewUser();
        await unit.BeginTransactionAsync();
        await new UserRepository(db).AddAsync(user);
        await unit.SaveChangesAsync();
        await unit.DisposeAsync();
        await unit.DisposeAsync();
        Assert.False(unit.HasActiveTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
        Assert.Null(db.Database.CurrentTransaction);
        Assert.True(await db.Database.CanConnectAsync());
        await Assert.ThrowsAsync<ObjectDisposedException>(() => unit.SaveChangesAsync());
        await using var verify = fixture.CreateContext();
        Assert.False(await verify.Users.AnyAsync(x => x.NormalizedEmail == user.NormalizedEmail));
    }

    [SqlServerTheory]
    [InlineData("save")]
    [InlineData("commit")]
    [InlineData("rollback")]
    public async Task CancellationStillCleansUpTransaction(string operation)
    {
        await using var db = fixture.CreateContext();
        await using var unit = new UnitOfWork(db);
        var user = NewUser();
        await unit.BeginTransactionAsync();
        await new UserRepository(db).AddAsync(user);
        if (operation != "save") await unit.SaveChangesAsync();
        var canceled = new CancellationToken(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operation switch
        {
            "save" => unit.SaveChangesAsync(canceled),
            "commit" => unit.CommitTransactionAsync(canceled),
            _ => unit.RollbackTransactionAsync(canceled)
        });
        Assert.False(unit.HasActiveTransaction);
        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
        await using var verify = fixture.CreateContext();
        Assert.False(await verify.Users.AnyAsync(x => x.NormalizedEmail == user.NormalizedEmail));
    }

    [SqlServerFact]
    public async Task CanceledBeginDoesNotLeaveTransactionOpen()
    {
        await using var db = fixture.CreateContext();
        await using var unit = new UnitOfWork(db);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => unit.BeginTransactionAsync(cancellationToken: new CancellationToken(true)));
        Assert.False(unit.HasActiveTransaction);
        Assert.Null(db.Database.CurrentTransaction);
    }

    [SqlServerFact]
    public async Task SaveFailureIsNotSwallowedAndTransactionIsReleased()
    {
        await using var db = fixture.CreateContext();
        var existing = NewUser();
        db.Add(existing);
        await db.SaveChangesAsync();
        await using var unit = new UnitOfWork(db);
        await unit.BeginTransactionAsync();
        var duplicate = NewUser();
        duplicate.NormalizedEmail = existing.NormalizedEmail;
        await new UserRepository(db).AddAsync(duplicate);
        await Assert.ThrowsAsync<DbUpdateException>(() => unit.SaveChangesAsync());
        Assert.False(unit.HasActiveTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
        await using var verify = fixture.CreateContext();
        Assert.Equal(1, await verify.Users.CountAsync(x => x.NormalizedEmail == existing.NormalizedEmail));
    }

    [SqlServerFact]
    public async Task StaleRowVersionConflictPropagatesThroughUnitOfWork()
    {
        await using var setup = fixture.CreateContext();
        var data = await TestScenario.CreateAsync(setup);
        await using var first = fixture.CreateContext();
        await using var second = fixture.CreateContext();
        var a = (await new AppointmentRepository(first).GetByIdAsync(data.AppointmentId, tracking: true))!;
        var b = (await new AppointmentRepository(second).GetByIdAsync(data.AppointmentId, tracking: true))!;
        a.Reason = "First";
        await using var firstUnit = new UnitOfWork(first);
        await firstUnit.SaveChangesAsync();
        b.Reason = "Stale";
        await using var secondUnit = new UnitOfWork(second);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondUnit.SaveChangesAsync());
        Assert.Empty(second.ChangeTracker.Entries());
    }
}
