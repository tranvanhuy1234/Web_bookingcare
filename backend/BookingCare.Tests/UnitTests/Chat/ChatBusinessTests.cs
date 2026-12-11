using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Services.Chat;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Enums;
namespace BookingCare.Tests.UnitTests.Chat;
public sealed class ChatBusinessTests
{
    [Theory]
    [InlineData(AppointmentStatus.Pending,true)]
    [InlineData(AppointmentStatus.Confirmed,true)]
    [InlineData(AppointmentStatus.Completed,true)]
    [InlineData(AppointmentStatus.Cancelled,false)]
    [InlineData(AppointmentStatus.Rejected,false)]
    [InlineData(AppointmentStatus.NoShow,false)]
    [InlineData(AppointmentStatus.Rescheduled,false)]
    public async Task Status_controls_new_send_but_never_history(AppointmentStatus status,bool open)
    {
        var h=new ChatHarness();h.Appointment=h.Appointment with{Status=status};var old=h.Add();
        Assert.Equal(ChatRules.Id(old.Id),(await h.Messages.GetMessageByIdAsync(ChatHarness.Id,old.Id)).Id);
        if(open)Assert.True((await h.Messages.SendMessageAsync(ChatHarness.Id,new(Guid.NewGuid(),"Xin chào",null))).Created);
        else await Assert.ThrowsAsync<ConflictException>(()=>h.Messages.SendMessageAsync(ChatHarness.Id,new(Guid.NewGuid(),"Xin chào",null)));
    }
    [Fact] public async Task Send_serializes_id_allocation_and_notifies_only_after_commit()
    {
        var h=new ChatHarness();var result=await h.Messages.SendMessageAsync(ChatHarness.Id,new(Guid.NewGuid(),"  Xin chào  ",null));
        Assert.True(result.Created);Assert.Equal("Xin chào",result.Message.Content);Assert.Equal(10,result.Message.SenderId);
        Assert.Equal(new[]{"Administration","Appointment","Conversation","User:10","User:20"},h.Locks);
        Assert.Equal(1,h.Work.Commits);Assert.Equal(2,h.Work.Saves);Assert.Single(h.Notices);
        Assert.Equal(new[]{"MessageReceived","ConversationUpdated","UnreadCountChanged"},h.Signals.Select(s=>s.Event));
        Assert.Equal(h.Rows[0].CreatedAt,h.Conversation.LastMessageAt);
    }
    [Fact] public async Task Same_guid_retry_after_appointment_closed_returns_same_without_side_effects()
    {
        var h=new ChatHarness();var request=new SendMessageRequest(Guid.NewGuid(),"Message",null);
        var first=await h.Messages.SendMessageAsync(ChatHarness.Id,request);var last=h.Conversation.LastMessageAt;
        h.Appointment=h.Appointment with{Status=AppointmentStatus.Cancelled};
        var retry=await h.Messages.SendMessageAsync(ChatHarness.Id,request);
        Assert.False(retry.Created);Assert.Equal(first.Message.Id,retry.Message.Id);Assert.Single(h.Rows);Assert.Single(h.Notices);Assert.Equal(3,h.Signals.Count);Assert.Equal(last,h.Conversation.LastMessageAt);
    }
    [Theory][InlineData(true)][InlineData(false)]
    public async Task Retry_never_resurrects_edited_or_deleted(bool deleted)
    {
        var h=new ChatHarness();var m=h.Add();var request=new SendMessageRequest(m.ClientMessageId,"Original unknown",null);
        m.IsDeleted=deleted;if(!deleted){m.Content="Changed";m.EditedAt=h.Time.Value.UtcDateTime;}
        var result=await h.Messages.SendMessageAsync(ChatHarness.Id,request);
        Assert.False(result.Created);Assert.Single(h.Rows);Assert.Empty(h.Notices);Assert.Empty(h.Signals);Assert.Equal(deleted,result.Message.IsDeleted);
    }
    [Fact]public async Task Same_guid_different_payload_or_conversation_conflicts()
    {
        var h=new ChatHarness();var m=h.Add();
        Assert.Equal("CLIENT_MESSAGE_ID_CONFLICT",(await Assert.ThrowsAsync<ConflictException>(()=>h.Messages.SendMessageAsync(ChatHarness.Id,new(m.ClientMessageId,"Different",null)))).ErrorCode);
        m.ConversationId++;
        await Assert.ThrowsAsync<ConflictException>(()=>h.Messages.SendMessageAsync(ChatHarness.Id,new(m.ClientMessageId,"Hello",null)));
        Assert.Empty(h.Signals);
    }
    [Fact]public async Task Muted_recipient_gets_live_chat_unread_and_unarchive_without_notification()
    {
        var h=new ChatHarness();h.State.Other.IsMuted=true;h.State.Other.IsArchived=true;h.State.Me.IsArchived=true;
        await h.Messages.SendMessageAsync(ChatHarness.Id,new(Guid.NewGuid(),"Hello",null));
        Assert.Empty(h.Notices);Assert.False(h.State.Other.IsArchived);Assert.True(h.State.Me.IsArchived);Assert.Contains(h.Signals,s=>s.Event=="UnreadCountChanged");
    }
    [Fact]public async Task Revoked_session_under_write_lock_cannot_send()
    {
        var h=new ChatHarness{SessionValid=false};
        await Assert.ThrowsAsync<UnauthorizedException>(()=>h.Messages.SendMessageAsync(ChatHarness.Id,new(Guid.NewGuid(),"Hello",null)));
        Assert.Empty(h.Rows);Assert.Empty(h.Signals);Assert.Equal(1,h.Work.Rollbacks);
    }
    [Fact]public async Task Notification_failure_aborts_commit_and_signals()
    {
        var h=new ChatHarness{NoticeFail=true};
        await Assert.ThrowsAsync<InvalidOperationException>(()=>h.Messages.SendMessageAsync(ChatHarness.Id,new(Guid.NewGuid(),"Hello",null)));
        Assert.Equal(0,h.Work.Commits);Assert.Equal(1,h.Work.Rollbacks);Assert.Empty(h.Signals);
    }
    [Fact]public async Task Signal_failure_does_not_undo_committed_message()
    {
        var h=new ChatHarness{SignalFail=true};
        Assert.True((await h.Messages.SendMessageAsync(ChatHarness.Id,new(Guid.NewGuid(),"Hello",null))).Created);
        Assert.Equal(1,h.Work.Commits);Assert.Equal(0,h.Work.Rollbacks);
    }
    [Theory][InlineData(null)][InlineData("")][InlineData("   ")][InlineData("\r\n\t")]
    public async Task Empty_text_rejected(string? text)
    {
        var h=new ChatHarness();await Assert.ThrowsAsync<ValidationException>(()=>h.Messages.SendMessageAsync(ChatHarness.Id,new(Guid.NewGuid(),text!,null)));Assert.Empty(h.Rows);
    }
    [Fact]public async Task Text_limit_and_empty_guid_rejected()
    {
        var h=new ChatHarness();
        await Assert.ThrowsAsync<ValidationException>(()=>h.Messages.SendMessageAsync(ChatHarness.Id,new(Guid.NewGuid(),new('x',4001),null)));
        await Assert.ThrowsAsync<ValidationException>(()=>h.Messages.SendMessageAsync(ChatHarness.Id,new(Guid.Empty,"Hello",null)));
        Assert.Empty(h.Rows);
    }
    [Theory][InlineData(true)][InlineData(false)]
    public async Task Reply_must_exist_live_in_same_conversation(bool deleted)
    {
        var h=new ChatHarness();var parent=h.Add(20);parent.IsDeleted=deleted;if(!deleted)parent.ConversationId++;
        await Assert.ThrowsAsync<ValidationException>(()=>h.Messages.SendMessageAsync(ChatHarness.Id,new(Guid.NewGuid(),"Reply",ChatRules.Id(parent.Id))));
        Assert.Single(h.Rows);
    }
    [Fact]public async Task Edit_hash_conflict_and_noop_keep_last_message_timestamp()
    {
        var h=new ChatHarness();var m=h.Add();var version=ChatRules.Version(m);
        await h.Messages.UpdateMessageAsync(ChatHarness.Id,m.Id,new(m.Content!,version));Assert.Null(m.EditedAt);Assert.Empty(h.Signals);
        var dto=await h.Messages.UpdateMessageAsync(ChatHarness.Id,m.Id,new("Changed",version));
        Assert.NotNull(m.EditedAt);Assert.NotEqual(version,dto.ExpectedVersion);Assert.Null(h.Conversation.LastMessageAt);
        await Assert.ThrowsAsync<ConflictException>(()=>h.Messages.UpdateMessageAsync(ChatHarness.Id,m.Id,new("Stale",version)));
    }
    [Theory][InlineData(15,true)][InlineData(16,false)]
    public async Task Edit_window_boundary(int age,bool allowed)
    {
        var h=new ChatHarness();var m=h.Add();m.CreatedAt=h.Time.Value.UtcDateTime.AddMinutes(-age);
        if(allowed)await h.Messages.UpdateMessageAsync(ChatHarness.Id,m.Id,new("Changed",ChatRules.Version(m)));
        else await Assert.ThrowsAsync<ConflictException>(()=>h.Messages.UpdateMessageAsync(ChatHarness.Id,m.Id,new("Changed",ChatRules.Version(m))));
    }
    [Fact]public async Task Other_sender_cannot_edit_or_delete()
    {
        var h=new ChatHarness();var m=h.Add(20);
        await Assert.ThrowsAsync<NotFoundException>(()=>h.Messages.UpdateMessageAsync(ChatHarness.Id,m.Id,new("Changed",ChatRules.Version(m))));
        await Assert.ThrowsAsync<NotFoundException>(()=>h.Messages.DeleteMessageAsync(ChatHarness.Id,m.Id,ChatRules.Version(m)));
    }
    [Fact]public async Task Tombstone_redacts_content_and_reply_quote_but_retains_database_constraint_content()
    {
        var h=new ChatHarness();var parent=h.Add();var reply=h.Add(20,"Reply");reply.ReplyToMessageId=parent.Id;
        await h.Messages.DeleteMessageAsync(ChatHarness.Id,parent.Id,ChatRules.Version(parent));
        var dto=await h.Messages.GetMessageByIdAsync(ChatHarness.Id,parent.Id);Assert.True(dto.IsDeleted);Assert.Null(dto.Content);Assert.Null(dto.Attachment);Assert.False(dto.CanEdit);Assert.False(dto.CanDelete);Assert.Equal("Hello",parent.Content);
        var quote=(await h.Messages.GetMessageByIdAsync(ChatHarness.Id,reply.Id)).ReplyTo;Assert.True(quote!.IsDeleted);Assert.Null(quote.ContentPreview);
    }
    [Fact]public async Task Read_watermark_is_monotonic_and_accepts_tombstone()
    {
        var h=new ChatHarness();var first=h.Add(20);var second=h.Add(20);second.IsDeleted=true;
        await h.Messages.MarkAsReadAsync(ChatHarness.Id,ChatRules.Id(second.Id));
        await h.Messages.MarkAsReadAsync(ChatHarness.Id,ChatRules.Id(first.Id));
        Assert.Equal(second.Id,h.State.Me.LastReadMessageId);Assert.Single(h.Signals,s=>s.Event=="MessageRead");Assert.Equal(0,(await h.Conversations.GetUnreadCountAsync()).UnreadCount);
        await Assert.ThrowsAsync<ValidationException>(()=>h.Messages.MarkAsReadAsync(ChatHarness.Id,"9"));
    }
    [Theory][InlineData("archive")][InlineData("unarchive")][InlineData("mute")][InlineData("unmute")]
    public async Task Preference_is_idempotent_and_own_member_only(string action)
    {
        var h=new ChatHarness();h.Appointment=h.Appointment with{Status=AppointmentStatus.Cancelled};
        await h.Conversations.SetPreferenceAsync(ChatHarness.Id,action);var n=h.Signals.Count;
        await h.Conversations.SetPreferenceAsync(ChatHarness.Id,action);
        Assert.Equal(n,h.Signals.Count);Assert.False(h.State.Other.IsArchived);Assert.False(h.State.Other.IsMuted);
    }
    [Fact]public async Task Eligibility_does_not_create_and_existing_closed_conversation_reopens()
    {
        var h=new ChatHarness{ConversationExists=false};
        Assert.True((await h.Conversations.GetEligibilityAsync(50)).CanCreate);Assert.Equal(0,h.Work.Commits);
        var created=await h.Conversations.CreateOrGetAsync(50);Assert.True(created.Created);Assert.Equal(2,h.Conversation.Members.Count);
        h.Appointment=h.Appointment with{Status=AppointmentStatus.Cancelled};
        Assert.False((await h.Conversations.CreateOrGetAsync(50)).Created);Assert.Equal(2,h.Conversation.Members.Count);
    }
    [Fact]public async Task Attachment_failure_known_rollback_compensates_own_new_file()
    {
        var h=new ChatHarness();h.Work.FailSave=1;
        await Assert.ThrowsAsync<InvalidOperationException>(()=>h.Messages.SendAttachmentAsync(ChatHarness.Id,Guid.NewGuid(),null,new(Stream.Null,"n.txt","text/plain",2)));
        Assert.Equal(1,h.FileSaves);Assert.Equal(1,h.FileDeletes);Assert.Empty(h.Signals);
    }
    [Fact]public async Task Unknown_commit_keeps_file_for_review()
    {
        var h=new ChatHarness();h.Work.UnknownCommit=true;
        await Assert.ThrowsAsync<IOException>(()=>h.Messages.SendAttachmentAsync(ChatHarness.Id,Guid.NewGuid(),null,new(Stream.Null,"n.txt","text/plain",2)));
        Assert.Equal(1,h.FileSaves);Assert.Equal(0,h.FileDeletes);Assert.Empty(h.Signals);
    }
    [Theory][InlineData(true)][InlineData(false)]
    public async Task Unauthorized_or_tombstone_download_never_opens_storage(bool authorized)
    {
        var h=new ChatHarness{CanRead=authorized};var m=h.Add();m.MessageType=MessageType.File;m.IsDeleted=true;
        await Assert.ThrowsAsync<NotFoundException>(()=>h.Messages.GetAttachmentAsync(ChatHarness.Id,m.Id));
    }
    [Fact]public async Task Invalid_cursor_fails_before_repository_paging()
    {
        var h=new ChatHarness();
        await Assert.ThrowsAsync<ValidationException>(()=>h.Messages.GetMessagesAsync(ChatHarness.Id,new(){BeforeId=1,AfterId=2}));
        await Assert.ThrowsAsync<ValidationException>(()=>h.Messages.GetMessagesAsync(ChatHarness.Id,new(){BeforeId=1}));
        await Assert.ThrowsAsync<ValidationException>(()=>h.Messages.GetMessagesAsync(ChatHarness.Id,new(){PageSize=101}));
    }
}
