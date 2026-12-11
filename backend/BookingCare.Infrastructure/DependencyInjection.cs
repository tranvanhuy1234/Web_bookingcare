using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Persistence;
using BookingCare.Infrastructure.Repositories;
using BookingCare.Infrastructure.Repositories.Common;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Data.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BookingCare.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFileStorageInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<Options.FileStorageOptions>(configuration.GetSection("FileStorage"));
        services.AddSingleton<Storage.LocalFileStorageService>();
        services.AddSingleton<BookingCare.Application.Interfaces.Storage.IFileStorageService>(
            provider => provider.GetRequiredService<Storage.LocalFileStorageService>());
        return services;
    }
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:DefaultConnection.");

        services.AddSingleton<BookingCare.Application.Interfaces.Chat.IChatPersistenceErrors,ChatPersistenceErrors>();
        services.AddSingleton<IReviewPersistenceErrors,ReviewPersistenceErrors>();
        services.AddSingleton<IAppointmentPersistenceErrors, AppointmentPersistenceErrors>();
        services.AddSingleton<ISchedulePersistenceErrors, SchedulePersistenceErrors>();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(new BookingCare.Application.Options.AuditOptions());
        services.TryAddScoped<BookingCare.Application.Interfaces.Auditing.IAuditEventBuffer,BookingCare.Application.Services.Auditing.AuditEventBuffer>();
        services.TryAddSingleton<BookingCare.Application.Interfaces.Auditing.IAuditDataSanitizer,BookingCare.Application.Services.Auditing.AuditDataSanitizer>();
        services.TryAddScoped<BookingCare.Application.Interfaces.Auditing.IAuditContextAccessor,Auditing.SystemAuditContext>();
        services.TryAddScoped<BookingCare.Application.Interfaces.Auditing.IAuditLogWriter,BookingCare.Application.Services.Auditing.AuditLogWriter>();
        services.AddScoped<Auditing.AuditEntryCollector>();
        services.AddScoped<BookingCare.Application.Interfaces.Auditing.IAuditEntryCollector>(p=>p.GetRequiredService<Auditing.AuditEntryCollector>());
        services.AddScoped<BookingCare.Application.Interfaces.Auditing.IAuditFailureStore>(_=>new Auditing.AuditFailureStore(connectionString));
        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddScoped<AuditableEntityInterceptor>();
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
            options.UseSqlServer(connectionString, sql =>
                    sql.MigrationsAssembly(typeof(AppDbContext).Assembly.GetName().Name))
                // Resolve interceptor trong composition callback của DI, không trong business service.
                .AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>(),serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>()));
        // Chỉ Role là danh mục nhỏ phù hợp với generic read hiện tại.
        // Không đăng ký open generic CRUD: không mở đường xóa dữ liệu lịch sử.
        services.AddScoped<IReadRepository<Role, int>, ReadRepository<Role, int>>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
        services.AddScoped<ISpecialtyRepository, SpecialtyRepository>();
        services.AddScoped<IDoctorRepository, DoctorRepository>();
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IDoctorScheduleRepository, DoctorScheduleRepository>();
        services.AddScoped<ITimeSlotRepository, TimeSlotRepository>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<IAppointmentStatusHistoryRepository, AppointmentStatusHistoryRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IStatisticsRepository, StatisticsRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}

