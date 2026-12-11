using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Domain.Entities;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace BookingCare.Tests.IntegrationTests.Authentication;

[Collection("SqlServer")]
public sealed class JwtAuthorizationAndTransportTests(SqlServerFixture fixture)
{
    [SqlServerTheory]
    [InlineData("expired")]
    [InlineData("signature")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("missing-sid")]
    [InlineData("missing-jti")]
    [InlineData("missing-sub")]
    [InlineData("missing-iat")]
    public async Task InvalidJwtIsRejected(string invalid)
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync(); using var client = session.Client;
        var original = new JwtSecurityTokenHandler().ReadJwtToken(session.Auth.AccessToken);
        var claims = original.Claims.Where(claim => claim.Type is not ("exp" or "nbf" or "iss" or "aud")).ToList();
        if (invalid == "missing-sid") claims.RemoveAll(claim => claim.Type == "sid");
        if (invalid == "missing-jti") claims.RemoveAll(claim => claim.Type == "jti");
        if (invalid == "missing-sub") claims.RemoveAll(claim => claim.Type == "sub");
        if (invalid == "missing-iat") claims.RemoveAll(claim => claim.Type == "iat");
        var now = DateTime.UtcNow;
        var signingKey = invalid == "signature" ? Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64)) : factory.SigningKey;
        var token = new JwtSecurityToken(invalid == "issuer" ? "Wrong" : "BookingCare", invalid == "audience" ? "Wrong" : "BookingCare.Web",
            claims, now.AddHours(-1), invalid == "expired" ? now.AddMinutes(-1) : now.AddMinutes(10),
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [SqlServerTheory]
    [InlineData(1, "admin", true)]
    [InlineData(2, "doctor", true)]
    [InlineData(3, "admin", false)]
    [InlineData(3, "doctor", false)]
    [InlineData(3, "patient", true)]
    [InlineData(1, "doctor-or-admin", true)]
    [InlineData(2, "doctor-or-admin", true)]
    public async Task PoliciesUseCurrentDatabaseRolesInsteadOfStaleJwt(int roleId, string policy, bool allowed)
    {
        await using var factory = new AuthTestFactory(fixture);
        var session = await factory.LoginAsync(); using var client = session.Client;
        await using var db = fixture.CreateContext();
        if (roleId != 3)
        {
            db.UserRoles.Add(new UserRole { UserId = session.User.UserId, RoleId = roleId, AssignedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
            var renewed = await AuthTestFactory.SendAsync(client, "login", new LoginRequest(session.User.Email, AuthTestFactory.Password));
            var renewedAuth = (await renewed.Content.ReadFromJsonAsync<AuthResponse>())!;
            client.DefaultRequestHeaders.Authorization = new("Bearer", renewedAuth.AccessToken);
            Assert.Contains(new JwtSecurityTokenHandler().ReadJwtToken(renewedAuth.AccessToken).Claims,
                claim => claim.Type == "role" && claim.Value == (roleId == 1 ? "Admin" : "Doctor"));
        }
        Assert.Equal(allowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden, (await client.GetAsync("/tests/policy/" + policy)).StatusCode);
        if (roleId != 3)
        {
            await db.UserRoles.Where(x => x.UserId == session.User.UserId && x.RoleId == roleId).ExecuteDeleteAsync();
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/tests/policy/" + policy)).StatusCode);
        }
    }

    [SqlServerFact]
    public async Task CsrfOriginCorsCookieAndHealthAreCorrect()
    {
        await using var factory = new AuthTestFactory(fixture);
        using var guest = factory.Client();
        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync("/api/health")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync("/swagger/index.html")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync("/swagger/v1/swagger.json")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await guest.PostAsJsonAsync("/api/auth/login", new LoginRequest("fake@example.invalid", AuthTestFactory.Password))).StatusCode);
        guest.DefaultRequestHeaders.Remove("Origin");
        guest.DefaultRequestHeaders.Add("Origin", "https://untrusted.invalid");
        var denied = await AuthTestFactory.SendAsync(guest, "login", new LoginRequest("fake@example.invalid", AuthTestFactory.Password));
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.False(denied.Headers.Contains("Access-Control-Allow-Origin"));
        var session = await factory.LoginAsync(); using var client = session.Client;
        client.DefaultRequestHeaders.Authorization = null;
        var response = await AuthTestFactory.SendAsync(client, "login", new LoginRequest(session.User.Email, AuthTestFactory.Password));
        var cookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("BookingCare.Refresh=")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Contains("path=/api/auth", cookie);
        Assert.Equal("http://localhost:5173", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("true", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Credentials")));
        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", json);
        Assert.DoesNotContain("refreshToken", json);
    }

    [SqlServerFact]
    public async Task RateLimitRejectsRequestsWith429()
    {
        await using var factory = new AuthTestFactory(fixture, rateLimit: 2);
        using var client = factory.Client();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/csrf")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/csrf")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.GetAsync("/api/auth/csrf")).StatusCode);
    }

    [SqlServerFact]
    public async Task LogoutWorksWithOnlyCookieAndSessionRevokeInvalidatesOtherDevice()
    {
        await using var factory = new AuthTestFactory(fixture);
        var first = await factory.LoginAsync(); using var client = first.Client;
        using var other = factory.Client();
        var logged = await AuthTestFactory.SendAsync(other, "login", new LoginRequest(first.User.Email, AuthTestFactory.Password));
        var auth = (await logged.Content.ReadFromJsonAsync<AuthResponse>())!;
        other.DefaultRequestHeaders.Authorization = new("Bearer", auth.AccessToken);
        var sessions = (await client.GetFromJsonAsync<SessionDto[]>("/api/auth/sessions"))!;
        Assert.Equal(2, sessions.Length);
        var second = sessions.Single(x => !x.IsCurrent);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestFactory.SendAsync(client, "sessions/" + second.SessionId, method: HttpMethod.Delete)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/api/auth/me")).StatusCode);
        client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestFactory.SendAsync(client, "logout")).StatusCode);
    }
}
