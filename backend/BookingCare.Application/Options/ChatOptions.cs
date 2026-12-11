namespace BookingCare.Application.Options;
public sealed class ChatOptions
{
    public int MaxMessageLength {get;set;}=4000;
    public int MaxImageSizeMB {get;set;}=5;
    public int MaxFileSizeMB {get;set;}=10;
    public int DefaultMessagePageSize {get;set;}=30;
    public int MaxMessagePageSize {get;set;}=100;
    public int EditMessageWindowMinutes {get;set;}=15;
    public int DeleteMessageWindowMinutes {get;set;}=15;
    public int TypingTimeoutSeconds {get;set;}=5;
    public int TypingThrottleMilliseconds {get;set;}=1000;
    public int TypingIdleMilliseconds {get;set;}=3000;
    public bool EnableRealtimeChat {get;set;}=true;
    public bool EnableAttachmentUpload {get;set;}=true;
    public string PrivateStoragePath {get;set;}="storage/private/chat";
    public long MaxImagePixels {get;set;}=12000000;
    public int MaxConnections {get;set;}=1024;
    public int MaxConnectionsPerUser {get;set;}=8;
    public int MaxJoinedConversations {get;set;}=16;
    public bool IsValid()=>MaxMessageLength is >0 and <=4000&&MaxImageSizeMB is >0 and <=5&&MaxFileSizeMB is >0 and <=10&&
        DefaultMessagePageSize>0&&DefaultMessagePageSize<=MaxMessagePageSize&&MaxMessagePageSize is >0 and <=100&&
        EditMessageWindowMinutes is >=0 and <=60&&DeleteMessageWindowMinutes is >=0 and <=60&&
        TypingTimeoutSeconds is >=2 and <=30&&TypingThrottleMilliseconds is >=500 and <=10000&&TypingIdleMilliseconds is >=1000 and <=10000&&
        MaxImagePixels is >0 and <=20000000&&MaxConnections is >0 and <=4096&&MaxConnectionsPerUser is >0 and <=16&&
        MaxJoinedConversations is >0 and <=32&&!string.IsNullOrWhiteSpace(PrivateStoragePath);
}
