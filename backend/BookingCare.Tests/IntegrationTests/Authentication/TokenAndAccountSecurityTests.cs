using System.Net;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Domain.Entities;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Tests.IntegrationTests.Authentication;

[Collection("SqlServer")]
public sealed class TokenAndAccountSecurityTests(SqlServerFixture fixture)
{
    private static HttpClient CopyCookie(AuthTestFactory factory, string cookie)
    {
        var client = factory.Client();
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        return client;
    }

    [SqlServerFact]
    public async Task RotationReplacesTokenAndReplayRevokesWholeFamily()
    {
        await using var factory = new AuthTestFactory(fixture);
        var initial = await factory.LoginAsync();
        using var client = initial.Client;
        var refreshed = await AuthTestFactory.SendAsync(client, "refresh");
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var auth = (await refreshed.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.DoesNotContain("refreshToken", await refreshed.Content.ReadAsStringAsync());
        await using var db = fixture.CreateContext();
        var stored = await db.RefreshTokens.Where(x => x.UserId == initial.User.UserId).OrderBy(x => x.Id).ToArrayAsync();
        Assert.Equal(2, stored.Length);
        Assert.NotNull(stored[0].RevokedAt);
        Assert.Equal(stored[1].Id, stored[0].ReplacedByTokenId);
        Assert.Equal(stored[0].TokenFamilyId, stored[1].TokenFamilyId);
        using var replay = CopyCookie(factory, initial.Cookie);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AuthTestFactory.SendAsync(replay, "refresh")).StatusCode);
        client.DefaultRequestHeaders.Authorization = new("Bearer", auth.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [SqlServerFact]
    public async Task ConcurrentRefreshCannotProduceTwoValidReplacements()
    {
        await using var factory = new AuthTestFactory(fixture);
        var initial = await factory.LoginAsync();
        initial.Client.Dispose();
        using var first = CopyCookie(factory, initial.Cookie); using var second = CopyCookie(factory, initial.Cookie);
        var results = await Task.WhenAll(AuthTestFactory.SendAsync(first, "refresh"), AuthTestFactory.SendAsync(second, "refresh"));
        Assert.Single(results, result => result.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, result => result.StatusCode == HttpStatusCode.Unauthorized);
        await using var db = fixture.CreateContext();
        var records = await db.RefreshTokens.Where(x => x.UserId == initial.User.UserId).ToArrayAsync();
        Assert.Equal(2, records.Length);
        Assert.All(records, token => Assert.NotNull(token.RevokedAt)); // Strict replay: winner family cũng bị thu hồi.
    }

    [SqlServerFact]
    public async Task ExpiredTokenAbsoluteFamilyAndInvalidCookieAreRejected()
    {
        await using var factory = new AuthTestFactory(fixture);
        var initial = await factory.LoginAsync();
        using var client = initial.Client;
        await using var db = fixture.CreateContext();
        await db.RefreshTokens.Where(x => x.UserId == initial.User.UserId).ExecuteUpdateAsync(update =>
            update.SetProperty(x => x.CreatedAt, DateTime.UtcNow.AddDays(-31)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await AuthTestFactory.SendAsync(client, "refresh")).StatusCode);
        using var invalid = CopyCookie(factory, "BookingCare.Refresh=not-a-valid-token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await AuthTestFactory.SendAsync(invalid, "refresh")).StatusCode);
        var expired = await factory.LoginAsync();
        using var expiredClient = expired.Client;
        await db.RefreshTokens.Where(x => x.UserId == expired.User.UserId).ExecuteUpdateAsync(update =>
            update.SetProperty(x => x.CreatedAt, DateTime.UtcNow.AddDays(-2)).SetProperty(x => x.ExpiresAt, DateTime.UtcNow.AddDays(-1)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await AuthTestFactory.SendAsync(expiredClient, "refresh")).StatusCode);
    }

    [SqlServerFact]
    public async Task SessionOwnershipAndLogoutAllAreEnforcedAtBackend()
    {
        await using var factory = new AuthTestFactory(fixture);
        var first = await factory.LoginAsync(); using var owner = first.Client;
        var stranger = await factory.LoginAsync(); using var other = stranger.Client;
        var sessions = (await owner.GetFromJsonAsync<SessionDto[]>("/api/auth/sessions"))!;
        var id = Assert.Single(sessions).SessionId;
        Assert.Equal(HttpStatusCode.NotFound, (await AuthTestFactory.SendAsync(other, "sessions/" + id, method: HttpMethod.Delete)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestFactory.SendAsync(owner, "logout-all")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/auth/me")).StatusCode);
    }

    [SqlServerFact]
    public async Task RefreshConcurrentWithLogoutAllLeavesNoActiveFamily()
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync(); using var owner = session.Client;
        using var refresh = CopyCookie(factory, session.Cookie);
        var requests = await Task.WhenAll(AuthTestFactory.SendAsync(refresh, "refresh"), AuthTestFactory.SendAsync(owner, "logout-all"));
        Assert.Equal(HttpStatusCode.NoContent, requests[1].StatusCode);
        Assert.Contains(requests[0].StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Unauthorized });
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync("/api/auth/me")).StatusCode);
        await using var db = fixture.CreateContext();
        Assert.False(await db.RefreshTokens.AnyAsync(x => x.UserId == session.User.UserId && x.RevokedAt == null));
    }

    [SqlServerFact]
    public async Task PasswordRecoveryIsSingleUseRevokesSessionsAndDoesNotAutoLogin()
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync(); using var original = session.Client;
        using var recovery = factory.Client();
        var response = await AuthTestFactory.SendAsync(recovery, "forgot-password", new ForgotPasswordRequest(session.User.Email));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var link = factory.Mail.Link(session.User.Email);
        var reset = new ResetPasswordRequest(session.User.Email, link["token"], "New river blossom 4567!", "New river blossom 4567!");
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestFactory.SendAsync(recovery, "reset-password", reset)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AuthTestFactory.SendAsync(recovery, "reset-password", reset)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await original.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await recovery.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await AuthTestFactory.SendAsync(recovery, "login", new LoginRequest(session.User.Email, reset.NewPassword))).StatusCode);
        await using var db = fixture.CreateContext();
        Assert.NotNull((await db.PasswordResetTokens.SingleAsync(x => x.UserId == session.User.UserId)).UsedAt);
    }

    [SqlServerFact]
    public async Task TwoResetRequestsCannotConsumeTheSameToken()
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync(); session.Client.Dispose();
        using var first = factory.Client(); using var second = factory.Client();
        await AuthTestFactory.SendAsync(first, "forgot-password", new ForgotPasswordRequest(session.User.Email));
        var link = factory.Mail.Link(session.User.Email);
        var reset = new ResetPasswordRequest(session.User.Email, link["token"], "Reset river lotus 8822!", "Reset river lotus 8822!");
        var results = await Task.WhenAll(AuthTestFactory.SendAsync(first, "reset-password", reset), AuthTestFactory.SendAsync(second, "reset-password", reset));
        Assert.Single(results, result => result.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(results, result => result.StatusCode == HttpStatusCode.BadRequest);
    }

    [SqlServerFact]
    public async Task ChangePasswordRequiresCurrentPasswordAndRevokesAllSessions()
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync(); using var client = session.Client;
        Assert.Equal(HttpStatusCode.BadRequest, (await AuthTestFactory.SendAsync(client, "change-password",
            new ChangePasswordRequest("Wrong current password", "Summer lotus pond 1122!", "Summer lotus pond 1122!"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestFactory.SendAsync(client, "change-password",
            new ChangePasswordRequest(AuthTestFactory.Password, "Summer lotus pond 1122!", "Summer lotus pond 1122!"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [SqlServerFact]
    public async Task PasswordResetCannotReopenDisabledOrDeletedAccount()
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync(); session.Client.Dispose();
        using var client = factory.Client();
        await AuthTestFactory.SendAsync(client, "forgot-password", new ForgotPasswordRequest(session.User.Email));
        var link = factory.Mail.Link(session.User.Email);
        await using var db = fixture.CreateContext();
        await db.Users.Where(x => x.Id == session.User.UserId).ExecuteUpdateAsync(update => update.SetProperty(x => x.IsActive, false));
        Assert.Equal(HttpStatusCode.BadRequest, (await AuthTestFactory.SendAsync(client, "reset-password",
            new ResetPasswordRequest(session.User.Email, link["token"], "Summer lotus pond 1122!", "Summer lotus pond 1122!"))).StatusCode);
        Assert.False(await db.Users.Where(x => x.Id == session.User.UserId).Select(x => x.IsActive).SingleAsync());
    }
}
