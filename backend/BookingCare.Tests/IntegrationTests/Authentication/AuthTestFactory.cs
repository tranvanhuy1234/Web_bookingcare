using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.Interfaces.Email;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using BookingCare.API.Extensions;

namespace BookingCare.Tests.IntegrationTests.Authentication;

public sealed class CapturedEmailSender : IEmailSender
{
    private int sendCalls;
    public int SendCalls => Volatile.Read(ref sendCalls);
    public bool DeliverySucceeds { get; set; } = true;
    public ConcurrentQueue<(string Recipient, string Body)> Messages { get; } = new();
    public Task<bool> SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref sendCalls);
        if (DeliverySucceeds) Messages.Enqueue((recipient, htmlBody));
        return Task.FromResult(DeliverySucceeds);
    }
    public Dictionary<string, string> Link(string recipient)
    {
        var html = Messages.Last(message => message.Recipient == recipient).Body;
        var match = Regex.Match(html, "href=\"([^\"]+)\"");
        var uri = new Uri(WebUtility.HtmlDecode(match.Groups[1].Value));
        return QueryHelpers.ParseQuery(uri.Query).ToDictionary(pair => pair.Key, pair => pair.Value.ToString());
    }
}

public sealed class AuthTestFactory(SqlServerFixture fixture, int rateLimit = 10000) : WebApplicationFactory<Program>
{
    public bool MissingSmtpConfiguration { get; set; }
    public string SigningKey { get; } = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
    public CapturedEmailSender Mail { get; } = new();
    public string AvatarDirectory { get; } = "TestResults/avatars/" + Guid.NewGuid().ToString("N");
    public BookingCare.Application.Interfaces.Storage.IFileStorageService? StorageOverride { get; set; }
    public Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? AdditionalInterceptor { get; set; }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        using var db = fixture.CreateContext();
        var connection = db.Database.GetConnectionString();
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connection,
            ["Jwt:SecretKey"] = SigningKey, ["Jwt:Issuer"] = "BookingCare", ["Jwt:Audience"] = "BookingCare.Web",
            ["RateLimiting:PermitLimit"] = rateLimit.ToString(), ["RateLimiting:AccountPermitLimit"] = "10000",
            ["Logging:LogLevel:Default"] = "None", ["Logging:LogLevel:Microsoft.EntityFrameworkCore"] = "None"
        }));
        builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<BookingCare.Infrastructure.Options.FileStorageOptions>(options => { options.AvatarDirectory = AvatarDirectory; options.SpecialtyDirectory = AvatarDirectory + "-specialties"; });
            if(StorageOverride is not null) {
                services.RemoveAll<BookingCare.Application.Interfaces.Storage.IFileStorageService>();
                services.AddSingleton(StorageOverride);
            }
            services.RemoveAll<Microsoft.Extensions.Options.IConfigureOptions<Microsoft.AspNetCore.RateLimiting.RateLimiterOptions>>();
            services.RemoveAll<AccountRateFilter>();
            services.AddBookingRateLimiting(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RateLimiting:PermitLimit"] = rateLimit.ToString(), ["RateLimiting:AccountPermitLimit"] = "10000"
            }).Build());
            var sql = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection);
            if (!sql.InitialCatalog.StartsWith("BookingCareDB_Tests_", StringComparison.Ordinal))
                throw new InvalidOperationException("Authentication test host refuses a non-test database.");
            // AddInfrastructure đã capture connection string lúc startup: thay registration, không chỉ config.
            services.RemoveAll<BookingCare.Infrastructure.Data.AppDbContext>();
            services.RemoveAll<DbContextOptions<BookingCare.Infrastructure.Data.AppDbContext>>();
            services.AddDbContext<BookingCare.Infrastructure.Data.AppDbContext>(options =>
            {
                options.UseSqlServer(connection).AddInterceptors(new BookingCare.Infrastructure.Data.Interceptors.AuditableEntityInterceptor());
                if (AdditionalInterceptor is not null) options.AddInterceptors(AdditionalInterceptor);
            });
            if (MissingSmtpConfiguration) services.PostConfigure<BookingCare.Infrastructure.Options.EmailOptions>(o => { o.Host = ""; o.SenderEmail = ""; });
            else { services.RemoveAll<IEmailSender>(); services.AddSingleton<IEmailSender>(Mail); }
            services.AddControllers().AddApplicationPart(typeof(PolicyProbeController).Assembly);
        });
    }
    public HttpClient Client()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var guard = Services.CreateScope();
        var actual = guard.ServiceProvider.GetRequiredService<BookingCare.Infrastructure.Data.AppDbContext>().Database.GetDbConnection().Database;
        if (!actual.StartsWith("BookingCareDB_Tests_", StringComparison.Ordinal))
            throw new InvalidOperationException("Test client refused: resolved DbContext is not a test database.");
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:5173");
        return client;
    }
    public static async Task<HttpResponseMessage> SendAsync(HttpClient client, string path, object? body = null, HttpMethod? method = null)
    {
        var csrf = await client.GetFromJsonAsync<Csrf>("/api/auth/csrf");
        var message = new HttpRequestMessage(method ?? HttpMethod.Post, "/api/auth/" + path);
        message.Headers.Add("X-CSRF-TOKEN", csrf!.RequestToken);
        if (body is not null) message.Content = JsonContent.Create(body);
        return await client.SendAsync(message);
    }
    public async Task<(HttpClient Client, RegisterResponse User, AuthResponse Auth, string Cookie)> LoginAsync(string? email = null, bool verified = false)
    {
        email ??= Guid.NewGuid().ToString("N") + "@example.invalid";
        var client = Client();
        var response = await SendAsync(client, "register", new RegisterRequest("Synthetic Auth", email, null, Password, Password));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = (await response.Content.ReadFromJsonAsync<RegisterResponse>())!;
        if (verified)
        {
            await using var db = fixture.CreateContext();
            await db.Users.Where(u => u.Id == user.UserId).ExecuteUpdateAsync(set => set.SetProperty(u => u.IsEmailVerified, true));
        }
        response = await SendAsync(client, "login", new LoginRequest(email, Password));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        var cookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("BookingCare.Refresh=")).Split(';')[0];
        client.DefaultRequestHeaders.Authorization = new("Bearer", auth.AccessToken);
        return (client, user, auth, cookie);
    }
    public const string Password = "Bamboo river lantern 903!";
    private sealed record Csrf(string RequestToken);
}

// Chỉ được nạp trong test factory; không nằm trong production API.
[ApiController, Route("tests/policy")]
public sealed class PolicyProbeController : ControllerBase
{
    [HttpGet("admin"), Authorize(Policy = "AdminOnly")] public IActionResult Admin() => Ok();
    [HttpGet("doctor"), Authorize(Policy = "DoctorOnly")] public IActionResult Doctor() => Ok();
    [HttpGet("patient"), Authorize(Policy = "PatientOnly")] public IActionResult Patient() => Ok();
    [HttpGet("doctor-or-admin"), Authorize(Policy = "DoctorOrAdmin")] public IActionResult DoctorOrAdmin() => Ok();
}
