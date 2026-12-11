using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Services.Chat;
using BookingCare.Application.Services.Users;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Tests.UnitTests.Schedules;
namespace BookingCare.Tests.UnitTests.Chat;
public sealed class ChatPrivacyTests
{
    private static (ChatAuthorizationService Auth,ChatHarness H,InterfaceFake Scope) Setup(ChatUserScope? scope=null)
    {
        var h=new ChatHarness();h.ConversationFake.Calls["GetChatScopeAsync"]=_=>Task.FromResult<ChatUserScope?>(scope??new(10,true,false,true));
        h.ConversationFake.Calls["GetForChatAsync"]=_=>Task.FromResult<Conversation?>(h.Conversation);
        var users=InterfaceFake.Create<IUserRepository>(out var u);u.Calls["GetWithRolesAsync"]=_=>Task.FromResult<User?>(new(){Id=10,IsActive=true});
        var security=InterfaceFake.Create<IAuthSecurityStore>(out _);var current=InterfaceFake.Create<ICurrentUserService>(out var c);c.Calls["get_UserId"]=_=>(int?)10;
        return(new(h.Repo,new(users,security,current)),h,h.ConversationFake);
    }
    [Fact]public async Task Admin_without_patient_or_doctor_role_cannot_read(){var x=Setup(new(10,false,false,false));await Assert.ThrowsAsync<ForbiddenException>(()=>x.Auth.ConversationAsync(ChatHarness.Id));}
    [Fact]public async Task Unrelated_active_patient_cannot_read(){var x=Setup(new(30,true,false,true));await Assert.ThrowsAsync<NotFoundException>(()=>x.Auth.ConversationAsync(ChatHarness.Id));}
    [Fact]public async Task Disabled_account_scope_cannot_read(){var x=Setup();x.Scope.Calls["GetChatScopeAsync"]=_=>Task.FromResult<ChatUserScope?>(null);await Assert.ThrowsAsync<UnauthorizedException>(()=>x.Auth.ConversationAsync(ChatHarness.Id));}
    [Theory][InlineData(0)][InlineData(1)][InlineData(2)][InlineData(3)]
    public async Task Malformed_membership_is_never_authorized(int mode)
    {
        var x=Setup();
        if(mode==0)x.H.Conversation.Members.Remove(x.H.State.Other);
        if(mode==1)x.H.Conversation.Members.Add(new(){UserId=30});
        if(mode==2)x.H.State.Other.LeftAt=DateTime.UtcNow;
        if(mode==3)x.H.State.Other.UserId=30;
        await Assert.ThrowsAsync<NotFoundException>(()=>x.Auth.ConversationAsync(ChatHarness.Id));
    }
    [Fact]public async Task Same_account_on_both_sides_is_rejected(){var x=Setup();x.H.Appointment=x.H.Appointment with{DoctorUserId=10};await Assert.ThrowsAsync<ConflictException>(()=>x.Auth.ConversationAsync(ChatHarness.Id));}
    [Theory][InlineData(ConversationType.Direct)][InlineData(ConversationType.Group)]
    public async Task Other_conversation_types_are_out_of_scope(ConversationType type){var x=Setup();x.H.Conversation.Type=type;await Assert.ThrowsAsync<NotFoundException>(()=>x.Auth.ConversationAsync(ChatHarness.Id));}
    [Fact]public async Task Inactive_profile_history_remains_readable_but_not_writable()
    {
        var x=Setup(new(10,true,false,false));x.H.Appointment=x.H.Appointment with{PatientEligible=false};
        Assert.False((await x.Auth.ConversationAsync(ChatHarness.Id)).CanSend);
        await Assert.ThrowsAsync<ConflictException>(()=>x.Auth.ConversationAsync(ChatHarness.Id,true));
    }
    [Fact]public async Task Inactive_conversation_history_remains_readable()
    {
        var x=Setup();x.H.Conversation.IsActive=false;Assert.False((await x.Auth.ConversationAsync(ChatHarness.Id)).CanSend);
        await Assert.ThrowsAsync<ConflictException>(()=>x.Auth.ConversationAsync(ChatHarness.Id,true));
    }
    [Theory][InlineData("0")][InlineData("-1")][InlineData("+1")][InlineData(" 1")][InlineData("9223372036854775808")][InlineData("1.0")][InlineData("1e3")]
    public void Invalid_decimal_id_rejected(string id)=>Assert.Throws<ValidationException>(()=>ChatRules.Parse(id));
    [Fact]public void Bigint_and_expected_version_are_lossless_and_sensitive_to_changes()
    {
        Assert.Equal(ChatHarness.Id,ChatRules.Parse(ChatRules.Id(ChatHarness.Id)));
        var h=new ChatHarness();var m=h.Add();var v=ChatRules.Version(m);Assert.Equal(64,v.Length);ChatRules.Expect(m,v.ToLowerInvariant());
        m.Content+="!";Assert.Throws<ConflictException>(()=>ChatRules.Expect(m,v));Assert.Throws<ValidationException>(()=>ChatRules.Expect(m,"bad"));
    }
}
