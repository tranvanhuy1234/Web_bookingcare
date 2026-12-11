using BookingCare.Application.Interfaces.Chat;
using Microsoft.Extensions.DependencyInjection;
namespace BookingCare.Infrastructure;
public static class ChatInfrastructureExtensions
{
    public static IServiceCollection AddChatInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<BookingCare.Application.Options.ChatOptions>,Storage.ChatStorageOptionsValidator>();
        services.AddSingleton<IChatPresenceService,Realtime.InMemoryChatPresenceService>();
        services.AddSingleton<IChatAttachmentValidator,Storage.ChatAttachmentValidator>();
        services.AddSingleton<IChatFileStorageService,Storage.LocalChatFileStorageService>();
        return services;
    }
}
