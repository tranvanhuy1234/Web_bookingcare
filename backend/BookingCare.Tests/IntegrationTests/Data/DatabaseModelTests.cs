using BookingCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Tests.IntegrationTests.Data;

public sealed class DatabaseModelTests
{
    [Fact]
    public void ModelHasExactly19TablesAndNoShadowOrCascadeForeignKeys()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;Integrated Security=True;TrustServerCertificate=True;").Options);
        var entities = context.Model.GetEntityTypes().ToArray();
        Assert.Equal(19, entities.Length);
        Assert.Equal(19, entities.Select(x => x.GetTableName()).Distinct().Count());
        Assert.All(entities.SelectMany(x => x.GetForeignKeys()), foreignKey =>
        {
            Assert.Equal(DeleteBehavior.NoAction, foreignKey.DeleteBehavior);
            Assert.All(foreignKey.Properties, property => Assert.False(property.IsShadowProperty()));
        });
        Assert.All(entities, entity => Assert.Empty(entity.GetDeclaredQueryFilters()));
        foreach (var entity in entities)
        {
            Assert.All(entity.GetProperties().Where(x => x.ClrType == typeof(decimal)),
                property => { Assert.Equal(18, property.GetPrecision()); Assert.Equal(2, property.GetScale()); });
        }
        Assert.Null(entities.Single(x => x.GetTableName() == "Messages").FindProperty("UpdatedAt"));
        Assert.Null(entities.Single(x => x.GetTableName() == "AuditLogs").FindProperty("UpdatedAt"));
        Assert.Null(entities.Single(x => x.GetTableName() == "AppointmentStatusHistories").FindProperty("UpdatedAt"));
    }
}
