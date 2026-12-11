using System.Net;
using System.Net.Http.Json;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Domain.Entities;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Tests.IntegrationTests.Authentication;

[Collection("SqlServer")]
public sealed class AuthenticationTests(SqlServerFixture fixture)
{
    [SqlServerFact]
    public async Task RegistrationIsAtomicPatientOnlyAndStoresNoPlaintextSecrets()
    {
        await using var factory = new AuthTestFactory(fixture);
        using var client = factory.Client();
        var email = Guid.NewGuid().ToString("N") + "@example.invalid";
        var result = await AuthTestFactory.SendAsync(client, "register", new { fullName = "Synthetic", email, password = AuthTestFactory.Password,
            confirmPassword = AuthTestFactory.Password, roles = new[] { "Admin" }, roleId = 1 });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        var user = (await result.Content.ReadFromJsonAsync<RegisterResponse>())!;
        Assert.False(user.IsEmailVerified);
        Assert.False(user.VerificationEmailSent);
        Assert.Equal(0, factory.Mail.SendCalls);
        Assert.Empty(factory.Mail.Messages);
        await using var db = fixture.CreateContext();
        var stored = await db.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role).SingleAsync(x => x.Id == user.UserId);
        Assert.NotEqual(AuthTestFactory.Password, stored.PasswordHash);
        Assert.Equal("Patient", Assert.Single(stored.UserRoles).Role.Name);
        Assert.True(await db.Patients.AnyAsync(x => x.UserId == user.UserId));
        Assert.False(await db.RefreshTokens.AnyAsync(x => x.UserId == user.UserId));
        Assert.DoesNotContain("passwordHash", await result.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await AuthTestFactory.SendAsync(client, "register",
            new RegisterRequest("Duplicate", email, null, AuthTestFactory.Password, AuthTestFactory.Password))).StatusCode);
    }

    [SqlServerTheory]
    [InlineData("bad-email", "Bamboo river lantern 903!", "Bamboo river lantern 903!")]
    [InlineData("valid@example.invalid", "short", "short")]
    [InlineData("valid@example.invalid", "123456789012345", "123456789012345")]
    [InlineData("valid@example.invalid", "Bamboo river lantern 903!", "Different password 456")]
    public async Task InvalidRegistrationsAreRejected(string email, string password, string confirmation)
    {
        await using var factory = new AuthTestFactory(fixture);
        using var client = factory.Client();
        Assert.Equal(HttpStatusCode.BadRequest, (await AuthTestFactory.SendAsync(client, "register",
            new RegisterRequest("Synthetic", email, null, password, confirmation))).StatusCode);
    }

    [SqlServerFact]
    public async Task ConcurrentRegistrationProducesOneAccountAndOneConflict()
    {
        await using var factory = new AuthTestFactory(fixture);
        using var first = factory.Client(); using var second = factory.Client();
        var email = Guid.NewGuid().ToString("N") + "@example.invalid";
        var request = new RegisterRequest("Race registration", email, null, AuthTestFactory.Password, AuthTestFactory.Password);
        var responses = await Task.WhenAll(AuthTestFactory.SendAsync(first, "register", request), AuthTestFactory.SendAsync(second, "register", request));
        Assert.Single(responses, result => result.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, result => result.StatusCode == HttpStatusCode.Conflict);
        await using var db = fixture.CreateContext();
        Assert.Equal(1, await db.Users.CountAsync(x => x.Email == email));
    }

    [SqlServerTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExistingAccountsCanLoginAccessProfileAndRefreshRegardlessOfVerification(bool verified)
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync(verified: verified);
        Assert.Equal(HttpStatusCode.OK, (await session.Client.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await AuthTestFactory.SendAsync(session.Client, "refresh")).StatusCode);
        Assert.Equal(0, factory.Mail.SendCalls);
        await using var db = fixture.CreateContext();
        Assert.Equal(verified, (await db.Users.FindAsync(session.User.UserId))!.IsEmailVerified);
    }

    [SqlServerFact]
    public async Task RemovedVerificationEndpointsAreAbsent()
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync();
        foreach(var path in new[] { "verify-email", "resend-verification" })
            Assert.Equal(HttpStatusCode.NotFound, (await AuthTestFactory.SendAsync(session.Client, path, new { })).StatusCode);
        var swagger = await session.Client.GetStringAsync("/swagger/v1/swagger.json");
        Assert.DoesNotContain("/api/auth/verify-email", swagger);
        Assert.DoesNotContain("/api/auth/resend-verification", swagger);
    }

    [SqlServerFact]
    public async Task MissingSmtpConfigurationDoesNotBlockStartupRegistrationOrLogin()
    {
        await using var factory = new AuthTestFactory(fixture) { MissingSmtpConfiguration = true };
        var session = await factory.LoginAsync();
        Assert.Equal(HttpStatusCode.OK, (await session.Client.GetAsync("/api/auth/me")).StatusCode);
        var forgot = await AuthTestFactory.SendAsync(session.Client, "forgot-password", new ForgotPasswordRequest(session.User.Email));
        Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);
        Assert.DoesNotContain("đã gửi", (await forgot.Content.ReadAsStringAsync()).ToLowerInvariant());
    }

    [SqlServerFact]
    public async Task EmailDeliveryFailureDoesNotRollbackCreatedAccount()
    {
        await using var factory = new AuthTestFactory(fixture);
        factory.Mail.DeliverySucceeds = false;
        using var client = factory.Client();
        var email = Guid.NewGuid().ToString("N") + "@example.invalid";
        var response = await AuthTestFactory.SendAsync(client, "register", new RegisterRequest("Synthetic", email, null, AuthTestFactory.Password, AuthTestFactory.Password));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = (await response.Content.ReadFromJsonAsync<RegisterResponse>())!;
        Assert.False(user.VerificationEmailSent);
        await using var db = fixture.CreateContext();
        Assert.True(await db.Users.AnyAsync(x => x.Id == user.UserId));
        Assert.Equal(0, factory.Mail.SendCalls);
        Assert.Equal(HttpStatusCode.OK, (await AuthTestFactory.SendAsync(client, "login", new LoginRequest(email, AuthTestFactory.Password))).StatusCode);
    }

    [SqlServerFact]
    public async Task LoginMeCookieAndLogoutRevokeExistingJwt()
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync();
        using var client = session.Client;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
        var list = await client.GetFromJsonAsync<SessionDto[]>("/api/auth/sessions");
        Assert.True(Assert.Single(list!).IsCurrent);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestFactory.SendAsync(client, "logout")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestFactory.SendAsync(client, "logout")).StatusCode);
    }

    [SqlServerFact]
    public async Task ConcurrentBadPasswordsDoNotLoseFailureCountsAndLockAccount()
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync();
        session.Client.Dispose();
        using var one = factory.Client(); using var two = factory.Client(); using var three = factory.Client();
        var bad = new LoginRequest(session.User.Email, "Wrong password long enough");
        var responses = await Task.WhenAll(AuthTestFactory.SendAsync(one, "login", bad), AuthTestFactory.SendAsync(two, "login", bad), AuthTestFactory.SendAsync(three, "login", bad));
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
        await using var db = fixture.CreateContext();
        Assert.Equal(3, await db.Users.Where(x => x.Id == session.User.UserId).Select(x => x.FailedLoginAttempts).SingleAsync());
        await AuthTestFactory.SendAsync(one, "login", bad);
        await AuthTestFactory.SendAsync(one, "login", bad);
        var user = await db.Users.AsNoTracking().SingleAsync(x => x.Id == session.User.UserId);
        Assert.Equal(5, user.FailedLoginAttempts);
        Assert.True(user.LockoutEnd > DateTime.UtcNow);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AuthTestFactory.SendAsync(one, "login", new LoginRequest(user.Email, AuthTestFactory.Password))).StatusCode);
    }

    [SqlServerTheory]
    [InlineData("inactive")]
    [InlineData("deleted")]
    [InlineData("locked")]
    public async Task ChangedAccountStateInvalidatesJwtImmediately(string state)
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync();
        using var client = session.Client;
        await using var db = fixture.CreateContext();
        var user = await db.Users.SingleAsync(x => x.Id == session.User.UserId);
        if (state == "inactive") user.IsActive = false;
        if (state == "deleted") user.IsDeleted = true;
        if (state == "locked") user.LockoutEnd = DateTime.UtcNow.AddMinutes(15);
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }
}
