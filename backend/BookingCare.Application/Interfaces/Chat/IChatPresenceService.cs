using BookingCare.Application.Options;
namespace BookingCare.Application.Interfaces.Chat;
public sealed record ChatConnection(string Id,int UserId,Guid SessionId,DateTime ExpiresAt,Action Abort);
public interface IChatPresenceService
{
    bool Add(ChatConnection connection);
    bool Remove(string id,out ChatConnection? removed,out long[] conversations);
    IReadOnlyList<ChatConnection> ForUser(int userId);
    ChatConnection? Find(string id);
    void Join(string connectionId,long conversationId);
    void Leave(string connectionId,long conversationId);
    bool HasJoined(string connectionId,long conversationId);
    bool StartTyping(string connectionId,long conversationId,DateTime now);
    bool StopTyping(string connectionId,long conversationId,DateTime now);
}
