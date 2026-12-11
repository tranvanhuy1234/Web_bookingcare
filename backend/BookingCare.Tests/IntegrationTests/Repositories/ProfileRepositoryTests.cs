using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Repositories;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Tests.IntegrationTests.Repositories;

[Collection("SqlServer")]
public sealed class ProfileRepositoryTests(SqlServerFixture fixture) : RepositoryTestBase(fixture)
{
    [SqlServerFact]
    public async Task UsersRolesAndCompositeRoleMutationsUseOneContext()
    {
        var users = new UserRepository(Db);
        var user = await Db.Users.SingleAsync(x => x.Id == Data.UserId);
        Assert.Equal(user.Id, (await users.GetByEmailAsync(user.NormalizedEmail))!.Id);
        Assert.Equal(user.Id, (await users.GetByNormalizedEmailAsync(user.NormalizedEmail))!.Id);
        Assert.True(await users.EmailExistsAsync(user.NormalizedEmail));
        Assert.False(await users.EmailExistsAsync(user.NormalizedEmail, user.Id));
        Assert.Single((await users.GetWithRolesAsync(user.Id))!.UserRoles);
        Assert.Equal("Doctor", Assert.Single(await new RoleRepository(Db).GetByUserIdAsync(user.Id)).Name);
        Assert.Equal(2, (await new RoleRepository(Db).GetByNameAsync("Doctor"))!.Id);
        var assignment = new UserRole { UserId = user.Id, RoleId = 3, AssignedAt = DateTime.UtcNow };
        await users.AddRoleAsync(assignment);
        Assert.Equal(EntityState.Added, Db.Entry(assignment).State);
        await Db.SaveChangesAsync();
        users.RemoveRole(assignment);
        Assert.Equal(EntityState.Deleted, Db.Entry(assignment).State);
        await Db.SaveChangesAsync();
        Assert.Single(await new RoleRepository(Db).GetByUserIdAsync(user.Id));
    }

    [SqlServerFact]
    public async Task UserSearchProjectsSafeModelsAndHasExplicitDeletedAccess()
    {
        var repository = new UserRepository(Db);
        var user = await Db.Users.SingleAsync(x => x.Id == Data.UserId);
        user.FullName = "Unique-" + Guid.NewGuid().ToString("N");
        await Db.SaveChangesAsync();
        var result = await repository.SearchAsync(new UserQuery(new PaginationParams(), user.FullName, true, "Doctor"));
        Assert.Equal(Data.UserId, Assert.Single(result.Items).Id);
        user.IsDeleted = true;
        await Db.SaveChangesAsync();
        Assert.Null(await repository.GetByIdAsync(user.Id));
        Assert.Null(await repository.GetByNormalizedEmailAsync(user.NormalizedEmail));
        Assert.NotNull(await repository.GetByNormalizedEmailAsync(user.NormalizedEmail, includeDeleted: true));
        Assert.Empty((await repository.SearchAsync(new UserQuery(new PaginationParams(), user.FullName))).Items);
        Assert.Single((await repository.SearchAsync(new UserQuery(new PaginationParams(), user.FullName, IncludeDeleted: true))).Items);
        Assert.True(await repository.EmailExistsAsync(user.NormalizedEmail));
        Assert.DoesNotContain(typeof(UserSummary).GetProperties(), property => property.Name.Contains("Hash"));
    }

    [SqlServerFact]
    public async Task TokenQueriesExcludeExpiredRevokedAndUsedTokensAndAllowTracking()
    {
        var now = DateTime.UtcNow.AddHours(1);
        RefreshToken Refresh(DateTime expiry, DateTime? revoked = null) => new()
        {
            UserId = Data.UserId, TokenHash = Guid.NewGuid().ToString("N"), TokenFamilyId = Guid.NewGuid(),
            ExpiresAt = expiry, RevokedAt = revoked
        };
        var active = Refresh(now.AddDays(1));
        Db.RefreshTokens.AddRange(active, Refresh(now.AddMinutes(-1)), Refresh(now.AddDays(1), now));
        PasswordResetToken Reset(DateTime expiry, DateTime? used = null, DateTime? revoked = null) => new()
        {
            UserId = Data.UserId, TokenHash = Guid.NewGuid().ToString("N"), ExpiresAt = expiry, UsedAt = used, RevokedAt = revoked
        };
        var resetActive = Reset(now.AddDays(1));
        Db.PasswordResetTokens.AddRange(resetActive, Reset(now.AddMinutes(-1)), Reset(now.AddDays(1), used: now), Reset(now.AddDays(1), revoked: now));
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
        var refresh = new RefreshTokenRepository(Db);
        var tokens = await refresh.GetActiveByUserIdAsync(Data.UserId, now);
        Assert.Equal(2, tokens.Count);
        Assert.Contains(tokens, x => x.Id == active.Id);
        Assert.Empty(Db.ChangeTracker.Entries());
        Assert.Equal(active.Id, (await refresh.GetByTokenHashAsync(active.TokenHash, tracking: true))!.Id);
        Assert.Equal(EntityState.Unchanged, Db.Entry(await Db.RefreshTokens.SingleAsync(x => x.Id == active.Id)).State);
        Assert.Single((await refresh.GetByFamilyIdAsync(active.TokenFamilyId, new PaginationParams())).Items);
        var reset = new PasswordResetTokenRepository(Db);
        Assert.Equal(2, (await reset.GetActiveByUserIdAsync(Data.UserId, now)).Count);
        Assert.Equal(resetActive.Id, (await reset.GetByTokenHashAsync(resetActive.TokenHash))!.Id);
        await Assert.ThrowsAsync<ArgumentException>(() => refresh.GetActiveByUserIdAsync(Data.UserId, DateTime.Now));
    }

    [SqlServerFact]
    public async Task SpecialtiesKeepDeletedUniquenessAndPublicListsFilterVisibility()
    {
        var repository = new SpecialtyRepository(Db);
        var specialty = await Db.Specialties.SingleAsync(x => x.Id == Data.SpecialtyId);
        Assert.Equal(specialty.Id, (await repository.GetBySlugAsync(specialty.Slug))!.Id);
        Assert.True(await repository.NameExistsAsync(specialty.Name));
        Assert.False(await repository.NameExistsAsync(specialty.Name, specialty.Id));
        Assert.False(await repository.SlugExistsAsync(specialty.Slug, specialty.Id));
        specialty.IsDeleted = true;
        await Db.SaveChangesAsync();
        Assert.Null(await repository.GetBySlugAsync(specialty.Slug));
        Assert.NotNull(await repository.GetBySlugAsync(specialty.Slug, includeDeleted: true));
        Assert.True(await repository.SlugExistsAsync(specialty.Slug));
        Assert.DoesNotContain(await repository.GetActiveAsync(), x => x.Id == specialty.Id);
    }

    [SqlServerFact]
    public async Task DoctorQueriesProjectSpecialtiesAndApplySearchFiltersAtSqlServer()
    {
        var repository = new DoctorRepository(Db);
        var doctor = await Db.Doctors.SingleAsync(x => x.Id == Data.DoctorId);
        doctor.ExperienceYears = 8;
        await Db.SaveChangesAsync();
        Assert.Equal(doctor.Id, (await repository.GetByUserIdAsync(Data.UserId))!.Id);
        var detail = await repository.GetWithSpecialtiesAsync(doctor.Id);
        Assert.Equal(Data.SpecialtyId, Assert.Single(detail!.Specialties).Id);
        Assert.Single((await repository.GetBySpecialtyIdAsync(Data.SpecialtyId, new PaginationParams())).Items);
        foreach (var sort in Enum.GetValues<DoctorSort>())
        {
            var matches = await repository.SearchAsync(new DoctorQuery(new PaginationParams(), SpecialtyId: Data.SpecialtyId,
                MinFee: 90_000m, MaxFee: 110_000m, MinExperienceYears: 5, Sort: sort));
            Assert.Equal(Data.DoctorId, Assert.Single(matches.Items).Id);
        }
        Assert.Empty((await repository.SearchAsync(new DoctorQuery(new PaginationParams(), SpecialtyId: Data.SpecialtyId, MaxFee: 50_000m))).Items);
        await repository.AddSpecialtyAsync(new DoctorSpecialty
        {
            DoctorId = doctor.Id, SpecialtyId = Data.OtherSpecialtyId, AssignedAt = DateTime.UtcNow
        });
        Assert.Equal(1, await Db.DoctorSpecialties.CountAsync(x => x.DoctorId == doctor.Id));
        await Db.SaveChangesAsync();
        Assert.Equal(2, (await repository.GetWithSpecialtiesAsync(doctor.Id))!.Specialties.Count);
        var relation = await Db.DoctorSpecialties.SingleAsync(x => x.DoctorId == doctor.Id && x.SpecialtyId == Data.SpecialtyId);
        relation.IsActive = false;
        await Db.SaveChangesAsync();
        Assert.Empty((await repository.GetBySpecialtyIdAsync(Data.SpecialtyId, new PaginationParams())).Items);
        Assert.DoesNotContain((await repository.GetWithSpecialtiesAsync(doctor.Id))!.Specialties, x => x.Id == Data.SpecialtyId);
    }

    [SqlServerFact]
    public async Task PublicDoctorsExcludeInactiveAndDeletedAccountsButHistoryCanBeExplicit()
    {
        var doctor = await Db.Doctors.SingleAsync(x => x.Id == Data.DoctorId);
        doctor.User.IsActive = false;
        await Db.SaveChangesAsync();
        var repository = new DoctorRepository(Db);
        Assert.Empty((await repository.GetBySpecialtyIdAsync(Data.SpecialtyId, new PaginationParams())).Items);
        Assert.False(Assert.Single((await repository.SearchAsync(new DoctorQuery(new PaginationParams(),
            SpecialtyId: Data.SpecialtyId, IsActive: false))).Items).IsActive);
        doctor.IsDeleted = true;
        await Db.SaveChangesAsync();
        Assert.Null(await repository.GetByUserIdAsync(Data.UserId));
        Assert.NotNull(await repository.GetByUserIdAsync(Data.UserId, includeDeleted: true));
    }

    [SqlServerFact]
    public async Task PatientsAreProjectedWithoutAuthenticationData()
    {
        var repository = new PatientRepository(Db);
        var patient = await Db.Patients.Include(x => x.User).SingleAsync(x => x.Id == Data.PatientId);
        Assert.Equal(Data.PatientId, (await repository.GetByUserIdAsync(patient.UserId))!.Id);
        Assert.Equal(patient.User.Email, (await repository.GetWithUserAsync(patient.Id))!.Email);
        patient.User.FullName = Guid.NewGuid().ToString("N");
        await Db.SaveChangesAsync();
        Assert.Single((await repository.SearchAsync(new PatientQuery(new PaginationParams(), patient.User.FullName))).Items);
        patient.IsActive = false;
        await Db.SaveChangesAsync();
        Assert.Empty((await repository.SearchAsync(new PatientQuery(new PaginationParams(), patient.User.FullName, true))).Items);
        patient.User.IsDeleted = true;
        await Db.SaveChangesAsync();
        Assert.Null(await repository.GetWithUserAsync(patient.Id));
        Assert.NotNull(await repository.GetWithUserAsync(patient.Id, includeDeletedUser: true));
        Assert.DoesNotContain(typeof(PatientSummary).GetProperties(), property => property.Name.Contains("Hash"));
    }
}
