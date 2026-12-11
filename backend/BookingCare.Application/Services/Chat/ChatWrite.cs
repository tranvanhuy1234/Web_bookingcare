using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Services.Users;
using Microsoft.Extensions.Logging;
namespace BookingCare.Application.Services.Chat;
public sealed class ChatWrite(IUserRepository users,IAppointmentRepository appointments,IConversationRepository conversations,
    IAuthSecurityStore security,UserManagementGuard guard,ICurrentUserService current,ITokenService tokens,IUnitOfWork work,IChatPersistenceErrors errors,IChatRealtimeSender realtime,ILogger<ChatWrite> logger)
{
    public async Task<T> RunAsync<T>(int appointmentId,long? conversationId,Func<Task<T>> action,CancellationToken ct)
    {
        try
        {
            await work.BeginTransactionAsync(cancellationToken:ct);await users.LockAdministrationAsync(ct);
            await appointments.LockAsync(appointmentId,ct);
            conversationId??=(await conversations.GetByAppointmentIdAsync(appointmentId,cancellationToken:ct))?.Id;
            if(conversationId.HasValue)await conversations.LockAsync(conversationId.Value,ct);
            var a=await conversations.GetChatAppointmentAsync(appointmentId,ct)??throw ChatRules.MissingConversation();
            foreach(var id in new[]{guard.CurrentId,a.PatientUserId,a.DoctorUserId}.Distinct().Order())await security.LockUserAsync(id,ct);
            if(!current.SessionId.HasValue||await tokens.ValidateSessionAsync(guard.CurrentId,current.SessionId.Value,ct) is null)throw new UnauthorizedException();
            var result=await action();await work.SaveChangesAsync(ct);await work.CommitTransactionAsync(ct);return result;
        }
        catch(Exception e)
        {
            if(work.HasActiveTransaction){try{await work.RollbackTransactionAsync(CancellationToken.None);}catch{}}
            var code=errors.ConflictCode(e);if(code is not null)throw new ConflictException("Dữ liệu Chat đã thay đổi hoặc đang được xử lý. Vui lòng tải lại.",code);
            throw;
        }
    }
    public async Task SignalAsync(ChatSignal signal,CancellationToken ct)
    {
        try{await realtime.PublishAsync(signal,ct);}
        catch(Exception e) when(e is not OperationCanceledException||!ct.IsCancellationRequested)
        {logger.LogWarning("Chat signal failed ({FailureType}).",e.GetType().Name);}
    }
}
