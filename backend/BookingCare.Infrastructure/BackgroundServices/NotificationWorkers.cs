using BookingCare.Application.Options;
using BookingCare.Application.Services.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
namespace BookingCare.Infrastructure.BackgroundServices;
public abstract class NotificationWorkerLoop(IServiceScopeFactory scopes,NotificationOptions options,TimeProvider time,ILogger logger,bool email):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if(!options.EnableHostedWorkers||email&&!options.EnableEmailNotifications)return;
        var interval=TimeSpan.FromSeconds(email?options.EmailProcessingIntervalSeconds:options.DispatchIntervalSeconds);
        try
        {
            while(!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    IReadOnlyList<long> ids;
                    await using(var scope=scopes.CreateAsyncScope())
                        ids=email?await scope.ServiceProvider.GetRequiredService<EmailNotificationProcessor>().CandidatesAsync(stoppingToken):
                            await scope.ServiceProvider.GetRequiredService<NotificationDispatcher>().CandidatesAsync(stoppingToken);
                    foreach(var id in ids.Distinct())
                    {
                        stoppingToken.ThrowIfCancellationRequested();
                        try
                        {
                            await using var scope=scopes.CreateAsyncScope();
                            if(email)await scope.ServiceProvider.GetRequiredService<EmailNotificationProcessor>().ProcessAsync(id,stoppingToken);
                            else await scope.ServiceProvider.GetRequiredService<NotificationDispatcher>().PublishAsync(id,stoppingToken);
                        }
                        catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){throw;}
                        catch(Exception e){logger.LogWarning("Notification item processing failed ({FailureType}).",e.GetType().Name);}
                    }
                }
                catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){throw;}
                catch(Exception e){logger.LogWarning("Notification cycle failed ({FailureType}).",e.GetType().Name);}
                await Task.Delay(interval,time,stoppingToken);
            }
        }
        catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){ /* Host shutdown. */ }
    }
}
public sealed class NotificationDispatchWorker(IServiceScopeFactory scopes,NotificationOptions options,TimeProvider time,ILogger<NotificationDispatchWorker> logger):
    NotificationWorkerLoop(scopes,options,time,logger,false);
public sealed class EmailNotificationWorker(IServiceScopeFactory scopes,NotificationOptions options,TimeProvider time,ILogger<EmailNotificationWorker> logger):
    NotificationWorkerLoop(scopes,options,time,logger,true);
