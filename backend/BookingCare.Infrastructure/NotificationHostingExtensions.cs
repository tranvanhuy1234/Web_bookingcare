using BookingCare.Infrastructure.BackgroundServices;
using Microsoft.Extensions.DependencyInjection;
namespace BookingCare.Infrastructure;
public static class NotificationHostingExtensions
{
    public static IServiceCollection AddNotificationWorkers(this IServiceCollection services)
    {
        services.AddHostedService<NotificationDispatchWorker>();
        services.AddHostedService<EmailNotificationWorker>();
        return services;
    }
}
