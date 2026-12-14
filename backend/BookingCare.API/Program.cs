using BookingCare.Application;
using BookingCare.Application.Interfaces.Services;
using BookingCare.API.Extensions;
using BookingCare.API.Middlewares;
using BookingCare.Infrastructure;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args.Where(argument => argument is not ("--bootstrap-admin" or "--require-test-database")).ToArray());
builder.Services.AddApplication();
builder.Services.AddOptions<BookingCare.Application.Options.AuditOptions>().Bind(builder.Configuration.GetSection("Audit")).Validate(o=>o.IsValid(),"Invalid audit configuration.").ValidateOnStart();
builder.Services.AddSingleton(p=>p.GetRequiredService<Microsoft.Extensions.Options.IOptions<BookingCare.Application.Options.AuditOptions>>().Value);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<BookingCare.Application.Interfaces.Auditing.IAuditContextAccessor,BookingCare.API.Services.AuditLogContextProvider>();
builder.Services.AddSingleton<BookingCare.API.Services.AuditSecurityGate>();
builder.Services.AddOptions<BookingCare.Application.Options.ChatOptions>()
    .Bind(builder.Configuration.GetSection("Chat")).Validate(o=>o.IsValid(),"Invalid Chat configuration.").ValidateOnStart();
builder.Services.AddSingleton(p=>p.GetRequiredService<Microsoft.Extensions.Options.IOptions<BookingCare.Application.Options.ChatOptions>>().Value);
builder.Services.AddChatInfrastructure();
builder.Services.AddScoped<BookingCare.Application.Interfaces.Chat.IChatRealtimeSender,BookingCare.API.Realtime.SignalRChatSender>();
builder.Services.AddOptions<BookingCare.Application.Options.NotificationOptions>()
    .Bind(builder.Configuration.GetSection("Notification"))
    .PostConfigure(o=>o.ReminderHours=builder.Configuration.GetSection("Notification:ReminderHours").Get<int[]>()??[24,2])
    .Validate(o=>o.IsValid(),"Invalid notification settings or email recipient allow-list.").ValidateOnStart();
builder.Services.AddSingleton(provider=>provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<BookingCare.Application.Options.NotificationOptions>>().Value);
builder.Services.AddNotificationWorkers();
builder.Services.AddSignalR(o=>o.MaximumReceiveMessageSize=8192);
builder.Services.AddSingleton<BookingCare.API.Realtime.NotificationConnectionRegistry>();
builder.Services.AddSingleton<Microsoft.AspNetCore.SignalR.IUserIdProvider,BookingCare.API.Realtime.NotificationUserIdProvider>();
builder.Services.AddScoped<BookingCare.Application.Interfaces.Notifications.INotificationRealtimeSender,BookingCare.API.Realtime.SignalRNotificationSender>();
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics",LogLevel.Warning);
builder.Services.AddOptions<BookingCare.Infrastructure.Options.EmailOptions>().Validate(o=>
    !builder.Configuration.GetValue<bool>("Notification:EnableEmailNotifications") ||
    !string.IsNullOrWhiteSpace(o.Host)&&o.Port is >0 and <=65535&&o.TimeoutSeconds is >0 and <=60&&
    System.Net.Mail.MailAddress.TryCreate(o.SenderEmail,out _) &&
    (o.EnableSsl||builder.Environment.IsDevelopment()&&o.Host is "localhost" or "127.0.0.1"),"Notification SMTP settings are incomplete.").ValidateOnStart();
builder.Services.AddOptions<BookingCare.Application.Options.AppointmentOptions>()
    .Bind(builder.Configuration.GetSection("Appointment")).Validate(options=>options.IsValid(),"Appointment configuration is invalid.").ValidateOnStart();
builder.Services.AddSingleton(provider=>provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<BookingCare.Application.Options.AppointmentOptions>>().Value);
builder.Services.AddOptions<BookingCare.Application.Options.ScheduleOptions>()
    .Bind(builder.Configuration.GetSection("Schedule"))
    .Validate(options => options.IsValid(), "Schedule configuration is invalid.")
    .ValidateOnStart();
builder.Services.AddSingleton(provider => provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<BookingCare.Application.Options.ScheduleOptions>>().Value);
builder.Services.AddAvatarStorage(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAuthInfrastructure(builder.Configuration, builder.Environment.IsDevelopment());
builder.Services.AddBookingAuthentication().AddBookingAuthorization();
builder.Services.AddBookingCors(builder.Configuration, builder.Environment.IsDevelopment());
builder.Services.AddBookingRateLimiting(builder.Configuration);
builder.Services.AddBookingSwagger();
builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
    options.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(new ValidationProblemDetails(
        new Dictionary<string, string[]> { ["request"] = ["Dữ liệu không hợp lệ."] }) { Status = 400, Title = "Validation" }));

var app = builder.Build();
if (args.Contains("--require-test-database", StringComparer.Ordinal))
{
    var target = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("DefaultConnection"));
    if (!target.InitialCatalog.StartsWith("BookingCareDB_Tests_", StringComparison.Ordinal))
        throw new InvalidOperationException("Test startup refuses a non-test database.");
    Console.WriteLine("Authentication test database guard passed.");
}
if (args.Contains("--bootstrap-admin", StringComparer.Ordinal))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<IAuthService>().BootstrapAdminAsync(
        builder.Configuration["Bootstrap:Email"] ?? throw new InvalidOperationException("Bootstrap email required."),
        builder.Configuration["Bootstrap:Password"] ?? throw new InvalidOperationException("Bootstrap password required."));
    Console.WriteLine("Admin created. Remove bootstrap secrets before running the API.");
    return;
}
if(!app.Services.GetRequiredService<BookingCare.Application.Options.AuditOptions>().Enabled)
    app.Logger.LogWarning("Audit is explicitly disabled; business and security events will not be persisted.");
if(app.Services.GetRequiredService<BookingCare.Application.Options.AuditOptions>() is {Enabled:true} auditConfiguration &&
    (!auditConfiguration.AuditAuthenticationEvents||!auditConfiguration.AuditSecurityEvents))
    app.Logger.LogWarning("An audit event category is explicitly disabled in server configuration.");
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<AuditContextMiddleware>();
app.UseMiddleware<BookingCare.API.Realtime.NotificationHubSecurityMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();
if (!app.Environment.IsDevelopment()) { app.UseHsts(); app.UseHttpsRedirection(); }
app.UseRouting();
app.UseCors("Frontend");
app.UseAvatars();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.UseMiddleware<AuthCsrfMiddleware>();
app.MapControllers();
app.MapHub<BookingCare.API.Hubs.NotificationHub>("/hubs/notifications",options=>options.CloseOnAuthenticationExpiration=true).RequireAuthorization();
app.MapHub<BookingCare.API.Hubs.ChatHub>("/hubs/chat",o=>o.CloseOnAuthenticationExpiration=true).RequireAuthorization();
app.Run();
public partial class Program;
