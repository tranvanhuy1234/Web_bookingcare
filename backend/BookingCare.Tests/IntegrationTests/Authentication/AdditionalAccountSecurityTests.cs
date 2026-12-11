using System.Net;
using System.Net.Http.Json;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BookingCare.Tests.IntegrationTests.Authentication;

[Collection("SqlServer")]
public sealed class AdditionalAccountSecurityTests(SqlServerFixture fixture)
{
    [SqlServerFact]
    public async Task BootstrapCreatesAdminOnlyWhenInvokedAndNeverElevatesExistingUser()
    {
        await using var factory = new AuthTestFactory(fixture);
        using var client = factory.Client(); // Guard xác nhận database thực tế trước bất kỳ write nào.
        var email = Guid.NewGuid().ToString("N") + "@example.invalid";
        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<IAuthService>().BootstrapAdminAsync(email, AuthTestFactory.Password);
        var login = await AuthTestFactory.SendAsync(client, "login", new LoginRequest(email, AuthTestFactory.Password));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(new[] { "Admin" }, (await login.Content.ReadFromJsonAsync<AuthResponse>())!.User.Roles);
        var patient = await factory.LoginAsync(); patient.Client.Dispose();
        await using var deniedScope = factory.Services.CreateAsyncScope();
        await Assert.ThrowsAsync<ConflictException>(() => deniedScope.ServiceProvider.GetRequiredService<IAuthService>()
            .BootstrapAdminAsync(patient.User.Email, AuthTestFactory.Password));
        await using var db = fixture.CreateContext();
        Assert.Equal(new[] { 3 }, await db.UserRoles.Where(x => x.UserId == patient.User.UserId).Select(x => x.RoleId).ToArrayAsync());
    }

    [SqlServerFact]
    public async Task RefreshConcurrentWithResetCannotPreserveAnOldSession()
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync(); using var owner = session.Client;
        using var resetClient = factory.Client(); using var refreshClient = factory.Client();
        refreshClient.DefaultRequestHeaders.Add("Cookie", session.Cookie);
        await AuthTestFactory.SendAsync(resetClient, "forgot-password", new ForgotPasswordRequest(session.User.Email));
        var link = factory.Mail.Link(session.User.Email);
        var requests = await Task.WhenAll(
            AuthTestFactory.SendAsync(refreshClient, "refresh"),
            AuthTestFactory.SendAsync(resetClient, "reset-password",
                new ResetPasswordRequest(session.User.Email, link["token"], "Reset parallel lotus 9911!", "Reset parallel lotus 9911!")));
        Assert.Equal(HttpStatusCode.NoContent, requests[1].StatusCode);
        Assert.Contains(requests[0].StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Unauthorized });
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync("/api/auth/me")).StatusCode);
        await using var db = fixture.CreateContext();
        Assert.False(await db.RefreshTokens.AnyAsync(x => x.UserId == session.User.UserId && x.RevokedAt == null));
    }

    [SqlServerFact]
    public async Task PasswordResetRejectsWrongUserExpiredAndRevokedTokens()
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync(); session.Client.Dispose();
        using var client = factory.Client();
        await AuthTestFactory.SendAsync(client, "forgot-password", new ForgotPasswordRequest(session.User.Email));
        var link = factory.Mail.Link(session.User.Email);
        Assert.Equal(HttpStatusCode.BadRequest, (await AuthTestFactory.SendAsync(client, "reset-password",
            new ResetPasswordRequest("wrong@example.invalid", link["token"], "Reset valid river 9911!", "Reset valid river 9911!"))).StatusCode);
        await using var db = fixture.CreateContext();
        await db.PasswordResetTokens.Where(x => x.UserId == session.User.UserId).ExecuteUpdateAsync(update =>
            update.SetProperty(x => x.CreatedAt, DateTime.UtcNow.AddHours(-1)).SetProperty(x => x.ExpiresAt, DateTime.UtcNow.AddMinutes(-1)));
        Assert.Equal(HttpStatusCode.BadRequest, (await AuthTestFactory.SendAsync(client, "reset-password",
            new ResetPasswordRequest(session.User.Email, link["token"], "Reset valid river 9911!", "Reset valid river 9911!"))).StatusCode);
        await AuthTestFactory.SendAsync(client, "forgot-password", new ForgotPasswordRequest(session.User.Email));
        link = factory.Mail.Link(session.User.Email);
        await db.PasswordResetTokens.Where(x => x.UserId == session.User.UserId).ExecuteUpdateAsync(update => update.SetProperty(x => x.RevokedAt, DateTime.UtcNow));
        Assert.Equal(HttpStatusCode.BadRequest, (await AuthTestFactory.SendAsync(client, "reset-password",
            new ResetPasswordRequest(session.User.Email, link["token"], "Reset valid river 9911!", "Reset valid river 9911!"))).StatusCode);
    }

    [SqlServerFact]
    public async Task UnknownEmailResponsesStayGenericAndSuccessfulLoginResetsFailureCount()
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync(); session.Client.Dispose();
        using var client = factory.Client();
        var known = await AuthTestFactory.SendAsync(client, "forgot-password", new ForgotPasswordRequest(session.User.Email));
        var unknown = await AuthTestFactory.SendAsync(client, "forgot-password", new ForgotPasswordRequest("missing@example.invalid"));
        Assert.Equal(await known.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
        await AuthTestFactory.SendAsync(client, "login", new LoginRequest(session.User.Email, "Wrong password long enough"));
        Assert.Equal(HttpStatusCode.OK, (await AuthTestFactory.SendAsync(client, "login", new LoginRequest(session.User.Email, AuthTestFactory.Password))).StatusCode);
        await using var db = fixture.CreateContext();
        Assert.Equal(0, await db.Users.Where(x => x.Id == session.User.UserId).Select(x => x.FailedLoginAttempts).SingleAsync());
    }
}
