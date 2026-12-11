using BookingCare.Application.Common.Pagination;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Repositories;
using BookingCare.Infrastructure.Repositories.Common;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Tests.IntegrationTests.Repositories;

[Collection("SqlServer")]
public sealed class GenericRepositoryTests(SqlServerFixture fixture) : RepositoryTestBase(fixture)
{
    [SqlServerFact]
    public async Task ReadsSupportIntLongExpressionsAndEmptyCollections()
    {
        var users = new ReadRepository<User, int>(Db);
        Assert.Equal(Data.UserId, (await users.GetByIdAsync(Data.UserId))!.Id);
        Assert.Null(await users.GetByIdAsync(int.MaxValue));
        Assert.Single(await users.FindAsync(x => x.Id == Data.UserId));
        Assert.Equal(Data.UserId, (await users.FirstOrDefaultAsync(x => x.Id == Data.UserId))!.Id);
        Assert.True(await users.AnyAsync(x => x.Id == Data.UserId));
        Assert.Equal(1, await users.CountAsync(x => x.Id == Data.UserId));
        Assert.Empty(await users.FindAsync(x => x.Id == int.MaxValue));
        var tokens = new ReadRepository<RefreshToken, long>(Db);
        var token = await tokens.FirstOrDefaultAsync(x => x.UserId == Data.UserId);
        Assert.Equal(token!.Id, (await tokens.GetByIdAsync(token.Id))!.Id);
        Assert.Equal(new[] { 1, 2, 3 }, (await new ReadRepository<Role, int>(Db).GetAllAsync()).Select(x => x.Id));
    }

    [SqlServerFact]
    public async Task WritesOnlyStageChangesAndNeverSaveImplicitly()
    {
        var roles = new Repository<Role, int>(Db); // Synthetic role only; CRUD không được đăng ký DI.
        var name = Guid.NewGuid().ToString("N");
        var role = new Role { Name = name };
        await roles.AddAsync(role);
        Assert.Equal(EntityState.Added, Db.Entry(role).State);
        await using var verify = Fixture.CreateContext();
        Assert.False(await verify.Roles.AnyAsync(x => x.Name == name));
        await Db.SaveChangesAsync();
        role.Description = "Changed";
        roles.Update(role);
        Assert.Equal(EntityState.Modified, Db.Entry(role).State);
        Assert.Null((await Db.Roles.AsNoTracking().SingleAsync(x => x.Id == role.Id)).Description);
        roles.Remove(role);
        Assert.Equal(EntityState.Deleted, Db.Entry(role).State);
        Assert.True(await Db.Roles.AsNoTracking().AnyAsync(x => x.Id == role.Id));
    }

    [SqlServerFact]
    public async Task RangeWritesStageOnlyRootEntities()
    {
        var repository = new Repository<Role, int>(Db);
        var roles = Enumerable.Range(0, 2).Select(_ => new Role { Name = Guid.NewGuid().ToString("N") }).ToArray();
        await repository.AddRangeAsync(roles);
        Assert.All(roles, role => Assert.Equal(EntityState.Added, Db.Entry(role).State));
        await Db.SaveChangesAsync();
        foreach (var role in roles) role.Description = "Range";
        repository.UpdateRange(roles);
        Assert.All(roles, role => Assert.Equal(EntityState.Modified, Db.Entry(role).State));
        repository.RemoveRange(roles);
        Assert.All(roles, role => Assert.Equal(EntityState.Deleted, Db.Entry(role).State));
    }

    [SqlServerFact]
    public async Task ReadDefaultsToNoTrackingAndTrackedReadIsExplicit()
    {
        Db.ChangeTracker.Clear();
        var repository = new UserRepository(Db);
        await repository.GetByIdAsync(Data.UserId);
        Assert.Empty(Db.ChangeTracker.Entries());
        var user = await repository.GetByIdAsync(Data.UserId, tracking: true);
        Assert.Equal(EntityState.Unchanged, Db.Entry(user!).State);
        user!.FullName = "Tracked change";
        Assert.True(Db.ChangeTracker.HasChanges());
    }

    [SqlServerFact]
    public async Task DetachedUpdateRequiresScalarSelectionAndDoesNotOverwriteOtherFields()
    {
        var user = await Db.Users.AsNoTracking().SingleAsync(x => x.Id == Data.UserId);
        var oldEmail = user.Email;
        Db.ChangeTracker.Clear();
        user.FullName = "Detached name";
        user.Email = "must-not-be-saved@example.invalid";
        var repository = new UserRepository(Db);
        Assert.Throws<ArgumentException>(() => repository.Update(user));
        repository.Update(user, x => x.FullName);
        await Db.SaveChangesAsync();
        var actual = await Db.Users.AsNoTracking().SingleAsync(x => x.Id == Data.UserId);
        Assert.Equal("Detached name", actual.FullName);
        Assert.Equal(oldEmail, actual.Email);
        Assert.Throws<ArgumentException>(() => repository.Update(user, x => x.Id));
    }

    [SqlServerFact]
    public async Task DetachedUpdateDoesNotTrackOrUpdateNavigationGraph()
    {
        var doctor = await Db.Doctors.AsNoTracking().Include(x => x.User).SingleAsync(x => x.Id == Data.DoctorId);
        var originalName = doctor.User.FullName;
        Db.ChangeTracker.Clear();
        doctor.Qualification = "Qualification";
        doctor.User.FullName = "Must not persist";
        new DoctorRepository(Db).Update(doctor, x => x.Qualification);
        Assert.DoesNotContain(Db.ChangeTracker.Entries<User>(), x => x.State == EntityState.Modified);
        await Db.SaveChangesAsync();
        Assert.Equal(originalName, await Db.Users.Where(x => x.Id == Data.UserId).Select(x => x.FullName).SingleAsync());
    }

    [SqlServerFact]
    public async Task PaginationUsesStableDatabaseOrderingAndCorrectCount()
    {
        var repository = new ReadRepository<User, int>(Db);
        var first = await repository.GetPagedAsync(new PaginationParams(1, 2), x => x.Id >= Data.UserId && x.Id <= Data.OutsiderId);
        var second = await repository.GetPagedAsync(new PaginationParams(2, 2), x => x.Id >= Data.UserId && x.Id <= Data.OutsiderId);
        Assert.Equal(3, first.TotalCount);
        Assert.Equal(2, first.TotalPages);
        Assert.Equal(2, first.Items.Count);
        Assert.Single(second.Items);
        Assert.True(first.Items[^1].Id < second.Items[0].Id);
        Assert.Empty((await repository.GetPagedAsync(new PaginationParams(50), x => x.Id == Data.UserId)).Items);
        Assert.Equal(0, (await repository.GetPagedAsync(new PaginationParams(), x => x.Id == int.MaxValue)).TotalPages);
    }

    [SqlServerTheory]
    [InlineData("GetById")]
    [InlineData("Find")]
    [InlineData("First")]
    [InlineData("Any")]
    [InlineData("Count")]
    [InlineData("Page")]
    [InlineData("Add")]
    [InlineData("AddRange")]
    public async Task CancellationPropagates(string operation)
    {
        var token = new CancellationToken(canceled: true);
        var repository = new Repository<Role, int>(Db);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            switch (operation)
            {
                case "GetById": await repository.GetByIdAsync(1, cancellationToken: token); break;
                case "Find": await repository.FindAsync(x => x.Id == 1, cancellationToken: token); break;
                case "First": await repository.FirstOrDefaultAsync(x => x.Id == 1, cancellationToken: token); break;
                case "Any": await repository.AnyAsync(cancellationToken: token); break;
                case "Count": await repository.CountAsync(cancellationToken: token); break;
                case "Page": await repository.GetPagedAsync(new PaginationParams(), cancellationToken: token); break;
                case "Add": await repository.AddAsync(new Role { Name = "Cancel" }, token); break;
                default: await repository.AddRangeAsync([new Role { Name = "Cancel" }], token); break;
            }
        });
    }
}
