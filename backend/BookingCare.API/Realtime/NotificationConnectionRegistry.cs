using System.Collections.Concurrent;
namespace BookingCare.API.Realtime;
public sealed record NotificationConnection(string ConnectionId,int UserId,Guid SessionId,DateTime ExpiresUtc,Action Abort);
public sealed class NotificationConnectionRegistry
{
    private readonly ConcurrentDictionary<string,NotificationConnection> connections=new();
    public void Add(NotificationConnection item)=>connections[item.ConnectionId]=item;
    public void Remove(string id)=>connections.TryRemove(id,out _);
    public IReadOnlyList<NotificationConnection> ForUser(int id)=>connections.Values.Where(c=>c.UserId==id).ToArray();
}
