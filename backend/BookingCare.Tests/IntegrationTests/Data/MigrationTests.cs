using Microsoft.EntityFrameworkCore;

namespace BookingCare.Tests.IntegrationTests.Data;

[Collection("SqlServer")]
public sealed class MigrationTests(SqlServerFixture fixture)
{
    [SqlServerFact]
    public async Task EmptySqlServerDatabaseMigratesTo19TablesAndThreeRoles()
    {
        await using var db = fixture.CreateContext();
        var count = await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS [Value] FROM sys.tables WHERE is_ms_shipped=0 AND name <> '__EFMigrationsHistory'").SingleAsync();
        Assert.Equal(19, count);
        var actualColumns = await db.Database.SqlQueryRaw<string>(
            "SELECT t.name + '.' + c.name AS [Value] FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id WHERE t.is_ms_shipped=0 AND t.name <> '__EFMigrationsHistory'").ToArrayAsync();
        var expectedColumns = db.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()
            .Select(property => entity.GetTableName() + "." + property.Name)).ToArray();
        Assert.Equal(expectedColumns.Order(), actualColumns.Order());
        Assert.Equal(8, (await db.Database.GetAppliedMigrationsAsync()).Count());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var roles = await db.Roles.OrderBy(x => x.Id).Select(x => x.Name).ToArrayAsync();
        Assert.Equal(new[] { "Admin", "Doctor", "Patient" }, roles);
        Assert.Equal(0, await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS [Value] FROM sys.foreign_keys WHERE delete_referential_action <> 0 OR is_disabled=1 OR is_not_trusted=1").SingleAsync());
    }

    [SqlServerFact]
    public async Task ExportedIdempotentScriptCanBeReapplied()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "database", "BookingCareDB.sql")))
            root = root.Parent;
        Assert.NotNull(root);
        var script = await File.ReadAllTextAsync(Path.Combine(root!.FullName, "database", "BookingCareDB.sql"));
        var batches = System.Text.RegularExpressions.Regex.Split(script, @"^GO\s*$",
            System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        await using var db = fixture.CreateContext();
        foreach (var batch in batches.Where(x => !string.IsNullOrWhiteSpace(x)))
            await db.Database.ExecuteSqlRawAsync(batch);
        Assert.Equal(8, (await db.Database.GetAppliedMigrationsAsync()).Count());
    }
}

