using System.Data;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Chat;
using BookingCare.Application.Services.Users;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Tests.UnitTests.Schedules;
using Microsoft.Extensions.Logging.Abstractions;
namespace BookingCare.Tests.UnitTests.Chat;
internal sealed class ChatWork:IUnitOfWork
{
    public bool HasActiveTransaction {get;private set;}public bool RollbackConfirmed {get;private set;}
    public int Saves,Commits,Rollbacks,FailSave;public bool UnknownCommit;
    public Task BeginTransactionAsync(IsolationLevel isolationLevel=IsolationLevel.ReadCommitted,CancellationToken cancellationToken=default)
    {Assert.False(HasActiveTransaction);HasActiveTransaction=true;RollbackConfirmed=false;return Task.CompletedTask;}
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken=default){Saves++;if(Saves==FailSave)throw new InvalidOperationException("Synthetic save");return Task.FromResult(1);}
    public Task CommitTransactionAsync(CancellationToken cancellationToken=default){if(UnknownCommit){HasActiveTransaction=false;throw new IOException("Synthetic unknown commit");}Commits++;HasActiveTransaction=false;return Task.CompletedTask;}
    public Task RollbackTransactionAsync(CancellationToken cancellationToken=default){Rollbacks++;RollbackConfirmed=true;HasActiveTransaction=false;return Task.CompletedTask;}
    public ValueTask DisposeAsync()=>ValueTask.CompletedTask;
}
internal sealed class ChatHarness
{
    public const long Id=9007199254740993;
    public FixedClock Time=new();public ChatWork Work=new();public ChatOptions Options=new();
    public int Actor=10;public bool CanRead=true,ConversationExists=true,NoticeFail,SignalFail,SessionValid=true;
    public int FileSaves,FileDeletes;public List<ChatNotice> Notices=[];public List<ChatSignal> Signals=[];public List<Message> Rows=[];public List<string> Locks=[];
    public Conversation Conversation=new(){Id=Id,AppointmentId=50,Type=ConversationType.Appointment,CreatedByUserId=10,IsActive=true,
        Members=new List<ConversationMember>{new(){ConversationId=Id,UserId=10},new(){ConversationId=Id,UserId=20}}};
    public ChatAppointment Appointment=new(50,AppointmentStatus.Pending,11,10,"Synthetic patient",null,true,21,20,"Synthetic doctor",null,true,"BC-UNIT",new(2026,12,10));
    public ChatState State=>new(Conversation,Appointment,new(Actor,Actor==10,Actor==20,true));
    public MessageService Messages;public ConversationService Conversations;public IConversationRepository Repo;public InterfaceFake ConversationFake,MessageFake,AuthFake;
    public IChatAuthorizationService Auth;
    public ChatHarness()
    {
        Repo=InterfaceFake.Create<IConversationRepository>(out ConversationFake);
        ConversationFake.Calls["GetChatAppointmentAsync"]=_=>Task.FromResult<ChatAppointment?>(Appointment);
        ConversationFake.Calls["LockAsync"]=a=>{Locks.Add("Conversation");return Task.CompletedTask;};
        ConversationFake.Calls["GetByAppointmentIdAsync"]=_=>Task.FromResult<Conversation?>(ConversationExists?Conversation:null);
        ConversationFake.Calls["AddAsync"]=a=>{Conversation=(Conversation)a[0]!;Conversation.Id=Id;foreach(var m in Conversation.Members)m.ConversationId=Id;ConversationExists=true;return Task.CompletedTask;};
        ConversationFake.Calls["GetChatCardAsync"]=_=>Task.FromResult<ConversationCard?>(new(Id,50,"BC-UNIT","Other",null,Actor==10?"Doctor":"Patient",null,null,Conversation.LastMessageAt,Time.Value.UtcDateTime,
            Rows.Count(m=>m.SenderId!=Actor&&!m.IsDeleted&&m.Id>(State.Me.LastReadMessageId??0)),State.Me.IsMuted,State.Me.IsArchived,State.CanSend));
        ConversationFake.Calls["CountChatUnreadAsync"]=_=>Task.FromResult(Rows.Count(m=>m.SenderId!=Actor&&!m.IsDeleted&&m.Id>(State.Me.LastReadMessageId??0)));
        Auth=InterfaceFake.Create<IChatAuthorizationService>(out AuthFake);
        AuthFake.Calls["CurrentAsync"]=_=>Task.FromResult(State.User);
        AuthFake.Calls["AppointmentAsync"]=a=>{if(!CanRead)throw ChatRules.MissingConversation();if((bool)a[1]!&&(!ChatRules.Open(Appointment.Status)||!Appointment.PatientEligible||!Appointment.DoctorEligible))throw new Application.Exceptions.ConflictException("Readonly","APPOINTMENT_CHAT_NOT_ALLOWED");return Task.FromResult(Appointment);};
        AuthFake.Calls["ConversationAsync"]=a=>{if(!CanRead)throw ChatRules.MissingConversation();if((bool)a[1]!&&!State.CanSend)throw new Application.Exceptions.ConflictException("Readonly","APPOINTMENT_CHAT_NOT_ALLOWED");return Task.FromResult(State);};
        var messages=InterfaceFake.Create<IMessageRepository>(out MessageFake);
        MessageFake.Calls["GetByClientMessageIdAsync"]=a=>Task.FromResult(Rows.SingleOrDefault(m=>m.SenderId==(int)a[0]!&&m.ClientMessageId==(Guid)a[1]!));
        MessageFake.Calls["GetChatMessageAsync"]=a=>Task.FromResult(Rows.SingleOrDefault(m=>m.ConversationId==(long)a[0]!&&m.Id==(long)a[1]!));
        MessageFake.Calls["GetChatRecordAsync"]=a=>Task.FromResult(Record((long)a[0]!, (long)a[1]!));
        MessageFake.Calls["AddAsync"]=a=>{var m=(Message)a[0]!;m.Id=Id+10+Rows.Count;Rows.Add(m);return Task.CompletedTask;};
        var users=InterfaceFake.Create<IUserRepository>(out var u);u.Calls["LockAdministrationAsync"]=_=>{Locks.Add("Administration");return Task.CompletedTask;};
        u.Calls["GetWithRolesAsync"]=_=>Task.FromResult<User?>(new(){Id=Actor,IsActive=true});
        var apps=InterfaceFake.Create<IAppointmentRepository>(out var ap);ap.Calls["LockAsync"]=_=>{Locks.Add("Appointment");return Task.CompletedTask;};
        var security=InterfaceFake.Create<IAuthSecurityStore>(out var sec);sec.Calls["LockUserAsync"]=a=>{Locks.Add("User:"+a[0]);return Task.CompletedTask;};
        var current=InterfaceFake.Create<ICurrentUserService>(out var c);c.Calls["get_UserId"]=_=>(int?)Actor;c.Calls["get_SessionId"]=_=>(Guid?)Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var tokens=InterfaceFake.Create<ITokenService>(out var t);t.Calls["ValidateSessionAsync"]=_=>Task.FromResult<CurrentUserDto?>(SessionValid?new(Actor,"Synthetic","synthetic@example.test",null,["Patient"]):null);
        var errors=InterfaceFake.Create<IChatPersistenceErrors>(out var e);e.Calls["ConflictCode"]=_=>(string?)null;
        var realtime=InterfaceFake.Create<IChatRealtimeSender>(out var r);r.Calls["PublishAsync"]=a=>{Assert.True(Work.Commits>0);Assert.False(Work.HasActiveTransaction);if(SignalFail)throw new IOException("Synthetic signal");Signals.Add((ChatSignal)a[0]!);return Task.CompletedTask;};
        var write=new ChatWrite(users,apps,Repo,security,new(users,security,current),current,tokens,Work,errors,realtime,NullLogger<ChatWrite>.Instance);
        var validation=InterfaceFake.Create<IChatAttachmentValidator>(out var v);v.Calls["ValidateAsync"]=_=>Task.FromResult(new ValidatedChatFile([1,2],"n.txt","text/plain",".txt",MessageType.File,new('a',64)));
        var files=InterfaceFake.Create<IChatFileStorageService>(out var f);
        f.Calls["SaveAsync"]=_=>{FileSaves++;return Task.FromResult(new StoredChatFile(Id+"/bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb_"+new string('a',64)+".txt","n.txt","text/plain",2,MessageType.File,new('a',64)));};
        f.Calls["DeleteAsync"]=_=>{FileDeletes++;Assert.False(Work.HasActiveTransaction);return Task.CompletedTask;};
        var notices=InterfaceFake.Create<IChatNotificationHandler>(out var n);n.Calls["HandleAsync"]=a=>{Assert.True(Work.HasActiveTransaction);if(NoticeFail)throw new InvalidOperationException("Synthetic notice");Notices.Add((ChatNotice)a[0]!);return Task.CompletedTask;};
        Messages=new(messages,Auth,write,Work,validation,files,notices,Options,Time,NullLogger<MessageService>.Instance);
        Conversations=new(Repo,Auth,write,Time);
    }
    public Message Add(int sender=10,string content="Hello")
    {var m=new Message{Id=Id+10+Rows.Count,ConversationId=Id,SenderId=sender,MessageType=MessageType.Text,ClientMessageId=Guid.NewGuid(),Content=content,CreatedAt=Time.Value.UtcDateTime};Rows.Add(m);return m;}
    private MessageRecord? Record(long id,long mid)
    {
        var m=Rows.SingleOrDefault(m=>m.Id==mid&&m.ConversationId==id);if(m is null)return null;
        var parent=Rows.FirstOrDefault(p=>p.Id==m.ReplyToMessageId&&p.ConversationId==id);
        return new(m,"Synthetic",parent is null?null:new(ChatRules.Id(parent.Id),"Synthetic",parent.MessageType,parent.IsDeleted?null:parent.Content,parent.IsDeleted));
    }
}
