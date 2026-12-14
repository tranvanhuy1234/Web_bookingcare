using BookingCare.Application.Common;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Interfaces.Email;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Models.Auditing;
using BookingCare.Application.Services.Auth;
using BookingCare.Application.Validators.Auth;
using BookingCare.Domain.Entities;
using BookingCare.Tests.UnitTests.Schedules;
using Microsoft.Extensions.Logging.Abstractions;
namespace BookingCare.Tests.UnitTests.Auditing;
public sealed class AuditAuthenticationTests
{
    private sealed class Harness
    {
        public User User=new(){Id=10,IsActive=true,IsEmailVerified=false,Email="synthetic@example.invalid",FullName="Synthetic"};
        public RefreshToken Old=new(){Id=100,UserId=10,TokenFamilyId=Guid.NewGuid(),ExpiresAt=DateTime.MaxValue};
        public FixedClock Clock=new();public bool Active;public List<string> Calls=[];public List<AuditEvent> Events=[];
        public PasswordCheck Check=PasswordCheck.Success;
        public IUnitOfWork Work;public IUserRepository Users;public IAuthSecurityStore Security;public ICurrentUserService Current;
        public IPasswordHasher Passwords;public ISecureTokenGenerator Secure;public IAuditLogWriter Audit;public IRefreshTokenRepository Tokens;
        public InterfaceFake Store;public AuthSettings Settings=new();
        public Harness()
        {
            Work=InterfaceFake.Create<IUnitOfWork>(out var w);
            w.Calls["BeginTransactionAsync"]=_=>{Assert.False(Active);Active=true;Calls.Add("begin");return Task.CompletedTask;};
            w.Calls["get_HasActiveTransaction"]=_=>Active;
            w.Calls["SaveChangesAsync"]=_=>{Assert.True(Active);Calls.Add("save");return Task.FromResult(1);};
            w.Calls["CommitTransactionAsync"]=_=>{Assert.True(Active);Active=false;Calls.Add("commit");return Task.CompletedTask;};
            Users=InterfaceFake.Create<IUserRepository>(out var u);u.Calls["GetByNormalizedEmailAsync"]=_=>Task.FromResult<User?>(User);
            u.Calls["GetWithRolesAsync"]=_=>Task.FromResult<User?>(User);u.Calls["GetByIdAsync"]=_=>Task.FromResult<User?>(User);
            Security=InterfaceFake.Create<IAuthSecurityStore>(out Store);
            Store.Calls["LockUserAsync"]=_=>{Assert.True(Active);return Task.CompletedTask;};
            Store.Calls["RevokeFamilyAsync"]=_=>{Assert.True(Active);Calls.Add("revoke");return Task.CompletedTask;};
            Store.Calls["RevokeUserSessionsAsync"]=Store.Calls["RevokeFamilyAsync"];Store.Calls["RevokeResetTokensAsync"]=Store.Calls["RevokeFamilyAsync"];
            Store.Calls["GetSessionStateAsync"]=_=>Task.FromResult<SessionState?>(new(Clock.Value.UtcDateTime,Clock.Value.UtcDateTime.AddDays(7),true));
            Current=InterfaceFake.Create<ICurrentUserService>(out var c);c.Calls["get_UserId"]=_=>(int?)10;c.Calls["get_SessionId"]=_=>(Guid?)Old.TokenFamilyId;c.Calls["get_IsAuthenticated"]=_=>true;
            Passwords=InterfaceFake.Create<IPasswordHasher>(out var p);p.Calls["Verify"]=_=>Check;p.Calls["Hash"]=_=>"synthetic-hash";
            Secure=InterfaceFake.Create<ISecureTokenGenerator>(out var s);s.Calls["Hash"]=_=>"synthetic-token-hash";s.Calls["Generate"]=_=>new string('x',43);
            Audit=InterfaceFake.Create<IAuditLogWriter>(out var a);a.Calls["Stage"]=args=>{Assert.True(Active);Events.Add((AuditEvent)args[0]!);Calls.Add("audit");return null;};
            a.Calls["Describe"]=args=>{Assert.True(Active);Events.Add(new((string)args[1]!,"User",User.Id.ToString()));return null;};
            Tokens=InterfaceFake.Create<IRefreshTokenRepository>(out var t);t.Calls["GetByTokenHashAsync"]=_=>Task.FromResult<RefreshToken?>(Old);
            t.Calls["AddAsync"]=args=>{((RefreshToken)args[0]!).Id=101;return Task.CompletedTask;};
        }
        public TokenService TokenService()
        {
            var jwt=InterfaceFake.Create<IJwtTokenGenerator>(out var j);j.Calls["Generate"]=_=>new GeneratedAccessToken("synthetic-access",Clock.Value.UtcDateTime.AddMinutes(15));
            return new(Users,Tokens,Security,Work,Secure,jwt,Current,Settings,Clock,NullLogger<TokenService>.Instance,Audit);
        }
    }
    [Fact]public async Task Login_success_is_explicit_inside_transaction_without_email_verification()
    {
        var h=new Harness();var roles=InterfaceFake.Create<IRoleRepository>(out _);var patients=InterfaceFake.Create<IPatientRepository>(out _);var tokens=InterfaceFake.Create<ITokenService>(out var t);
        t.Calls["CreateSessionAsync"]=_=>{Assert.True(h.Active);return Task.FromResult(new TokenResult(new("synthetic-access",h.Clock.Value.UtcDateTime,new(10,"Synthetic","synthetic@example.invalid",null,["Patient"])),"synthetic-refresh",h.Clock.Value.UtcDateTime.AddDays(7)));};
        var auth=new AuthService(h.Users,roles,patients,h.Work,h.Security,h.Passwords,tokens,h.Current,h.Settings,h.Clock,new(h.Settings),new(h.Settings),h.Audit);
        await auth.LoginAsync(new("synthetic@example.invalid","Synthetic password"),null,null);
        var e=Assert.Single(h.Events);Assert.Equal(AuditActions.LoginSucceeded,e.Action);Assert.Equal(10,e.ActorUserId);Assert.Null(e.NewValues);
        Assert.Equal("audit",h.Calls[^2]);Assert.Equal("commit",h.Calls[^1]);
    }
    [Fact]public async Task Failed_login_lockout_is_preserved_and_does_not_log_entered_password()
    {
        var h=new Harness{Check=PasswordCheck.Failed};h.User.FailedLoginAttempts=4;
        var roles=InterfaceFake.Create<IRoleRepository>(out _);var patients=InterfaceFake.Create<IPatientRepository>(out _);var tokens=InterfaceFake.Create<ITokenService>(out _);
        var auth=new AuthService(h.Users,roles,patients,h.Work,h.Security,h.Passwords,tokens,h.Current,h.Settings,h.Clock,new(h.Settings),new(h.Settings),h.Audit);
        await Assert.ThrowsAsync<UnauthorizedException>(()=>auth.LoginAsync(new("synthetic@example.invalid","PRIVATE PASSWORD"),null,null));
        Assert.NotNull(h.User.LockoutEnd);Assert.Equal(AuditActions.AccountLockout,Assert.Single(h.Events).Action);Assert.Equal("commit",h.Calls[^1]);
        Assert.DoesNotContain("PRIVATE",System.Text.Json.JsonSerializer.Serialize(h.Events));
    }
    [Fact]public async Task Refresh_success_keeps_rotation_and_one_minimal_event()
    {
        var h=new Harness();await h.TokenService().RefreshAsync(new string('x',43));
        Assert.Equal(101,h.Old.ReplacedByTokenId);Assert.NotNull(h.Old.RevokedAt);
        Assert.Equal(AuditActions.RefreshSucceeded,Assert.Single(h.Events).Action);Assert.Equal(2,h.Calls.Count(c=>c=="save"));Assert.Equal("commit",h.Calls[^1]);
    }
    [Fact]public async Task Refresh_replay_revokes_family_and_records_once_without_tokens()
    {
        var h=new Harness();h.Old.ReplacedByTokenId=101;
        var e=await Assert.ThrowsAsync<UnauthorizedException>(()=>h.TokenService().RefreshAsync(new string('x',43)));
        Assert.Equal("RefreshReplay",e.ErrorCode);Assert.Equal(AuditActions.TokenReplay,Assert.Single(h.Events).Action);Assert.False(h.Events[0].IsSuccess);Assert.True(h.Events[0].Anonymous);Assert.Contains("revoke",h.Calls);
    }
    [Theory][InlineData("logout",AuditActions.Logout)][InlineData("all",AuditActions.LogoutAll)][InlineData("session",AuditActions.SessionRevoked)]
    public async Task Session_revoke_executeupdate_has_explicit_audit_before_commit(string kind,string expected)
    {
        var h=new Harness();var t=h.TokenService();
        if(kind=="logout")await t.LogoutAsync(null);else if(kind=="all")await t.LogoutAllAsync();else await t.RevokeSessionAsync(h.Old.TokenFamilyId);
        Assert.Equal(expected,Assert.Single(h.Events).Action);Assert.Equal(new[]{"begin","revoke","audit","commit"},h.Calls);
    }
    [Fact]public async Task Password_change_records_event_without_old_or_new_password_values()
    {
        var h=new Harness();var reset=InterfaceFake.Create<IPasswordResetTokenRepository>(out _);var email=InterfaceFake.Create<IEmailSender>(out _);
        var service=new AccountSecurityService(h.Users,reset,h.Security,h.Work,h.Passwords,h.Secure,email,h.Current,h.Settings,h.Clock,new(),new(h.Settings),new(h.Settings),h.Audit);
        var password="Synthetic safe phrase 2026!";
        await service.ChangePasswordAsync(new("old-private-password",password,password));
        var e=Assert.Single(h.Events);Assert.Equal(AuditActions.PasswordChanged,e.Action);Assert.Null(e.OldValues);Assert.Null(e.NewValues);Assert.Equal("commit",h.Calls[^1]);
    }
}
