using BookingCare.Infrastructure.Data;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore.Storage;

namespace BookingCare.Tests.IntegrationTests.Repositories;

public abstract class RepositoryTestBase(SqlServerFixture fixture) : IAsyncLifetime
{
    protected SqlServerFixture Fixture { get; } = fixture;
    private protected AppDbContext Db = null!;
    private protected TestScenario Data = null!;
    private protected IDbContextTransaction Transaction = null!;

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(SqlServerFixture.EnvironmentKey))) return;
        Db = Fixture.CreateContext();
        Transaction = await Db.Database.BeginTransactionAsync();
        Data = await TestScenario.CreateAsync(Db);
    }

    public async Task DisposeAsync()
    {
        if (Transaction is not null) await Transaction.DisposeAsync();
        if (Db is not null) await Db.DisposeAsync();
    }
}
