using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Services.Auth;
using BookingCare.Application.Validators.Auth;
using Microsoft.Extensions.DependencyInjection;
namespace BookingCare.Application;
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IDashboardService,Services.Dashboard.DashboardService>();
        services.AddScoped<IAuditLogService,Services.Auditing.AuditLogService>();
        services.AddScoped<Interfaces.Chat.IChatAuthorizationService,Services.Chat.ChatAuthorizationService>();
        services.AddScoped<Interfaces.Chat.IConversationService,Services.Chat.ConversationService>();
        services.AddScoped<Interfaces.Chat.IMessageService,Services.Chat.MessageService>();
        services.AddScoped<Interfaces.Chat.IChatNotificationHandler,Services.Chat.ChatNotificationHandler>();
        services.AddScoped<Services.Chat.ChatWrite>();
        services.AddScoped<Services.Reviews.ReviewAccess>();
        services.AddScoped<IReviewService,Services.Reviews.ReviewService>();
        services.AddScoped<IReviewModerationService,Services.Reviews.ReviewModerationService>();
        services.AddScoped<IReviewReplyService,Services.Reviews.ReviewReplyService>();
        services.AddScoped<IRatingService,Services.Reviews.RatingService>();
        services.AddScoped<IReviewNotificationHandler,Services.Reviews.ReviewNotificationHandler>();
        services.AddSingleton<Services.Reviews.ReviewModerationPolicy>();
        services.AddSingleton<Interfaces.Notifications.INotificationTemplateFactory,Services.Notifications.NotificationTemplateFactory>();
        services.AddSingleton<Services.Notifications.NotificationEmailPolicy>();
        services.AddSingleton<Services.Notifications.NotificationEmailTemplateFactory>();
        services.AddScoped<Interfaces.Notifications.INotificationCreator,Services.Notifications.NotificationCreator>();
        services.AddScoped<Services.Notifications.ReminderScheduler>();
        services.AddScoped<Interfaces.Notifications.IAppointmentNotificationHandler,Services.Notifications.AppointmentNotificationHandler>();
        services.AddScoped<Interfaces.Notifications.INotificationService,Services.Notifications.NotificationService>();
        services.AddScoped<Services.Notifications.NotificationDispatcher>();
        services.AddScoped<Services.Notifications.EmailNotificationProcessor>();
        services.AddScoped<Services.Appointments.AppointmentAccess>();
        services.AddScoped<Services.Appointments.AppointmentBookingValidator>();
        services.AddScoped<IAppointmentService,Services.Appointments.AppointmentService>();
        services.AddSingleton<Interfaces.Common.IAppointmentCodeGenerator,Common.AppointmentCodeGenerator>();
        services.AddSingleton<Interfaces.Common.IAppointmentStatusTransitionPolicy,Services.Appointments.AppointmentStatusTransitionPolicy>();
        services.AddScoped<Services.Schedules.ScheduleAccess>();
        services.AddScoped<Common.ScheduleClock>();
        services.AddSingleton<Interfaces.Common.ITimeSlotGenerator, Common.TimeSlotGenerator>();
        services.AddScoped<IScheduleService, Services.Schedules.ScheduleService>();
        services.AddScoped<ITimeSlotService, Services.Schedules.TimeSlotService>();
        services.AddScoped<Services.Profiles.ProfileWorkflow>();
        services.AddScoped<IDoctorService,Services.Doctors.DoctorService>();
        services.AddScoped<IPatientService,Services.Patients.PatientService>();
        services.AddScoped<ISpecialtyService, Services.Specialties.SpecialtyService>();
        services.AddSingleton<Interfaces.Common.ISlugGenerator, Common.SlugGenerator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<Services.Users.UserManagementGuard>();
        services.AddScoped<IUserService, Services.Users.UserService>();
        services.AddScoped<IRoleService, Services.Roles.RoleService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAccountSecurityService, AccountSecurityService>();
        services.AddScoped<RegisterRequestValidator>();
        services.AddScoped<LoginRequestValidator>();
        services.AddScoped<ForgotPasswordRequestValidator>();
        services.AddScoped<ResetPasswordRequestValidator>();
        services.AddScoped<ChangePasswordRequestValidator>();
        return services;
    }
}
