using BookingCare.Infrastructure.Data;

namespace BookingCare.Tests.IntegrationTests.Data;

// SQL cases remain discoverable but cannot execute under the no-test-database policy.
public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute() => Skip = SqlServerFixture.DisabledReason;
}

public sealed class SqlServerTheoryAttribute : TheoryAttribute
{
    public SqlServerTheoryAttribute() => Skip = SqlServerFixture.DisabledReason;
}

/// <summary>Preserves historical test contracts without connecting, migrating or creating databases.</summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public const string EnvironmentKey = "BOOKINGCARE_TEST_CONNECTION_STRING";
    public const string DisabledReason = "SQL integration disabled: project policy prohibits separate test databases. See docs/TestingGuide.md.";

    public AppDbContext CreateContext() => throw new InvalidOperationException(DisabledReason);
    public Task InitializeAsync() => Task.CompletedTask;
    public Task DisposeAsync() => Task.CompletedTask;
}

[CollectionDefinition("SqlServer")]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>;
