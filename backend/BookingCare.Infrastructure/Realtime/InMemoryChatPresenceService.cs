using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Options;
namespace BookingCare.Infrastructure.Realtime;
// Bounded registry only; scoped API adapter validates sessions before any use for delivery/presence.
public sealed class InMemoryChatPresenceService(ChatOptions options):IChatPresenceService
{
    private sealed class Entry(ChatConnection c){public ChatConnection Connection=c;public HashSet<long> Joined=[];public Dictionary<long,DateTime> Typing=[];public Dictionary<long,DateTime> LastStart=[];}
    private readonly object gate=new();private readonly Dictionary<string,Entry> entries=new();
    public bool Add(ChatConnection c)
    {
        lock(gate)
        {
            if(entries.Count>=options.MaxConnections||entries.Values.Count(e=>e.Connection.UserId==c.UserId)>=options.MaxConnectionsPerUser)throw new InvalidOperationException("Chat connection limit reached.");
            var first=!entries.Values.Any(e=>e.Connection.UserId==c.UserId);entries[c.Id]=new(c);return first;
        }
    }
    public bool Remove(string id,out ChatConnection? removed,out long[] conversations)
    {
        lock(gate)
        {
            if(!entries.Remove(id,out var e)){removed=null;conversations=[];return false;}
            removed=e.Connection;conversations=e.Joined.ToArray();return !entries.Values.Any(x=>x.Connection.UserId==e.Connection.UserId);
        }
    }
    public IReadOnlyList<ChatConnection> ForUser(int id){lock(gate)return entries.Values.Where(e=>e.Connection.UserId==id).Select(e=>e.Connection).ToArray();}
    public ChatConnection? Find(string id){lock(gate)return entries.GetValueOrDefault(id)?.Connection;}
    public void Join(string id,long c){lock(gate){var e=entries.GetValueOrDefault(id)??throw new InvalidOperationException("Connection unavailable.");if(!e.Joined.Contains(c)&&e.Joined.Count>=options.MaxJoinedConversations)throw new InvalidOperationException("Conversation subscription limit.");e.Joined.Add(c);}}
    public void Leave(string id,long c){lock(gate){if(entries.TryGetValue(id,out var e)){e.Joined.Remove(c);e.Typing.Remove(c);e.LastStart.Remove(c);}}}
    public bool HasJoined(string id,long c){lock(gate)return entries.TryGetValue(id,out var e)&&e.Joined.Contains(c);}
    public bool StartTyping(string id,long c,DateTime now)
    {
        lock(gate)
        {
            if(!entries.TryGetValue(id,out var e)||!e.Joined.Contains(c))return false;
            if(e.LastStart.TryGetValue(c,out var last)&&(now-last).TotalMilliseconds<options.TypingThrottleMilliseconds)return false;
            e.LastStart[c]=now;e.Typing[c]=now.AddSeconds(options.TypingTimeoutSeconds);return true;
        }
    }
    public bool StopTyping(string id,long c,DateTime now)
    {
        lock(gate)
        {
            if(!entries.TryGetValue(id,out var e)||!e.Typing.Remove(c))return false;
            return !entries.Values.Any(other=>other.Connection.UserId==e.Connection.UserId&&other.Typing.GetValueOrDefault(c)>now);
        }
    }
}
