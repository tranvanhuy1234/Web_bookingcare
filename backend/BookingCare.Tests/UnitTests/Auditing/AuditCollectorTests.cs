using BookingCare.Application.Constants;
using BookingCare.Application.Models.Auditing;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Auditing;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Auditing;
using BookingCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Tests.UnitTests.Auditing;
public sealed class AuditCollectorTests
{
    static AppDbContext Db()=>new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=localhost;Database=MetadataOnly;Integrated Security=True;TrustServerCertificate=True;").Options);
    static (AuditEntryCollector Collector,AuditEventBuffer Buffer) New(){var o=new AuditOptions();var b=new AuditEventBuffer(o);return(new(b,o),b);}
    [Theory][InlineData(true,AuditActions.Deactivated)][InlineData(false,AuditActions.Activated)]
    public void State_change_has_only_changed_values(bool initial,string action)
    {
        using var db=Db();var user=new User{Id=10,IsActive=initial,FullName="Private",PasswordHash="Secret"};db.Attach(user);user.IsActive=!initial;
        var (c,b)=New();c.Capture(db);c.CompleteSave();var e=Assert.Single(b.Pending);
        Assert.Equal(action,e.Action);Assert.Equal("10",e.EntityId);Assert.DoesNotContain("Secret",e.NewValues);Assert.DoesNotContain("FullName",e.NewValues);Assert.Contains("IsActive",e.OldValues);
    }
    [Theory][InlineData(false,AuditActions.SoftDeleted)][InlineData(true,AuditActions.Restored)]
    public void Soft_delete_and_restore_are_distinct(bool original,string action)
    {
        using var db=Db();var r=new Review{Id=2,IsDeleted=original};db.Attach(r);r.IsDeleted=!original;var(c,b)=New();c.Capture(db);c.CompleteSave();Assert.Equal(action,Assert.Single(b.Pending).Action);
    }
    [Theory][InlineData(AppointmentStatus.Confirmed,AuditActions.StatusChanged)][InlineData(AppointmentStatus.Cancelled,AuditActions.Cancelled)][InlineData(AppointmentStatus.Rescheduled,AuditActions.Rescheduled)]
    public void Appointment_actions_do_not_capture_reason(AppointmentStatus next,string action)
    {
        using var db=Db();var a=new Appointment{Id=50,Status=AppointmentStatus.Pending};db.Attach(a);a.Status=next;var(c,b)=New();c.Capture(db);c.CompleteSave();var e=Assert.Single(b.Pending);Assert.Equal(action,e.Action);Assert.Contains("Pending",e.OldValues);Assert.Contains(next.ToString(),e.NewValues);
    }
    [Theory][InlineData("timestamp")][InlineData("message")][InlineData("token")][InlineData("read")][InlineData("dispatch")][InlineData("chatNotice")]
    public void Noise_or_private_entities_produce_no_audit(string kind)
    {
        using var db=Db();
        if(kind=="timestamp"){var u=new User{Id=10};db.Attach(u);u.UpdatedAt=DateTime.UtcNow;}
        if(kind=="message")db.Add(new Message{Id=1,Content="SECRET"});
        if(kind=="token")db.Add(new RefreshToken{TokenHash="SECRET"});
        if(kind=="read"){var n=new Notification{Id=1};db.Attach(n);n.IsRead=true;n.ReadAt=DateTime.UtcNow;}
        if(kind=="dispatch"){var n=new Notification{Id=1};db.Attach(n);n.PublishedAt=DateTime.UtcNow;n.RetryCount=1;}
        if(kind=="chatNotice")db.Add(new Notification{Id=1,Type=NotificationType.NewMessage,Content="SECRET"});
        var(c,b)=New();c.Capture(db);c.CompleteSave();Assert.Empty(b.Pending);Assert.Equal(System.Data.ConnectionState.Closed,db.Database.GetDbConnection().State);
    }
    [Fact]public void Generated_identity_is_resolved_after_save_not_temporary()
    {
        using var db=Db();var u=new User{FullName="Private"};db.Add(u);var(c,b)=New();c.Capture(db);Assert.Empty(b.Pending);
        db.Entry(u).Property(x=>x.Id).CurrentValue=345;db.Entry(u).Property(x=>x.Id).IsTemporary=false;c.CompleteSave();Assert.Equal("345",Assert.Single(b.Pending).EntityId);
    }
    [Fact]public void Generated_relationship_keys_are_refreshed_after_save()
    {
        using var db=Db();var user=new User();var profile=new Patient{User=user,IsActive=true};db.Add(profile);
        var(c,b)=New();c.Capture(db);
        db.Entry(user).Property(x=>x.Id).CurrentValue=500;db.Entry(user).Property(x=>x.Id).IsTemporary=false;
        db.Entry(profile).Property(x=>x.Id).CurrentValue=600;db.Entry(profile).Property(x=>x.Id).IsTemporary=false;
        db.ChangeTracker.DetectChanges();c.CompleteSave();
        var p=Assert.Single(b.Pending,x=>x.EntityName=="Patient");Assert.Contains("\"UserId\":500",p.NewValues);Assert.DoesNotContain("-214",p.NewValues);
    }
    [Fact]public void Unresolved_generated_identity_is_rejected()
    {
        using var db=Db();db.Add(new User());var(c,b)=New();c.Capture(db);Assert.Throws<InvalidOperationException>(()=>c.CompleteSave());Assert.Empty(b.Pending);
    }
    [Fact]public void Physical_delete_and_composite_key_are_explicit()
    {
        using var db=Db();var role=new UserRole{UserId=10,RoleId=2};db.Attach(role);db.Remove(role);
        var(c,b)=New();c.Capture(db);c.CompleteSave();var e=Assert.Single(b.Pending);Assert.Equal(AuditActions.RoleRemoved,e.Action);Assert.Equal("UserId:10|RoleId:2",e.EntityId);Assert.Null(e.NewValues);
    }
    [Fact]public void No_duplicate_on_unchanged_second_save_and_no_recursive_audit()
    {
        using var db=Db();var u=new User{Id=10};db.Attach(u);u.IsActive=false;var(c,b)=New();c.Capture(db);c.CompleteSave();Assert.Single(b.Pending);
        db.ChangeTracker.AcceptAllChanges();db.Add(new AuditLog{Action=AuditActions.Updated});c.Capture(db);c.CompleteSave();Assert.Single(b.Pending);
    }
    [Fact]public void Semantic_description_replaces_generic_action()
    {
        using var db=Db();var r=new Review{Id=2,ModerationStatus=ReviewModerationStatus.Pending};db.Attach(r);r.ModerationStatus=ReviewModerationStatus.Published;
        var(c,b)=New();b.Describe(r,AuditActions.Approved);c.Capture(db);c.CompleteSave();Assert.Equal(AuditActions.Approved,Assert.Single(b.Pending).Action);
    }
    [Fact]public void Personal_and_review_changes_store_names_only()
    {
        using var db=Db();var r=new Review{Id=2,Comment="Private before",DoctorReply="Private reply"};db.Attach(r);r.Comment="Private after";var(c,b)=New();c.Capture(db);c.CompleteSave();
        var e=Assert.Single(b.Pending);Assert.Contains("Comment",e.NewValues);Assert.DoesNotContain("Private",e.NewValues);Assert.DoesNotContain("DoctorReply",e.NewValues);
    }
    [Theory][InlineData(true)][InlineData(false)]
    public void AuditLog_cannot_be_modified_or_deleted_even_when_capture_disabled(bool delete)
    {
        using var db=Db();var a=new AuditLog{Id=1,Action=AuditActions.Created};db.Attach(a);if(delete)db.Remove(a);else a.Action=AuditActions.Updated;
        var b=new AuditEventBuffer(new());var c=new AuditEntryCollector(b,new(){Enabled=false});Assert.Throws<InvalidOperationException>(()=>c.Capture(db));
    }
    [Fact]public void Schedule_slot_creation_is_aggregated_but_block_remains_per_slot()
    {
        using var db=Db();var s=new DoctorSchedule{Id=30,DoctorId=21};s.TimeSlots.Add(new(){Id=40,DoctorSchedule=s});s.TimeSlots.Add(new(){Id=41,DoctorSchedule=s});db.Add(s);
        var(c,b)=New();c.Capture(db);c.CompleteSave();Assert.Equal("DoctorSchedule",Assert.Single(b.Pending).EntityName);Assert.Contains("\"SlotCount\":2",b.Pending[0].NewValues);
        b.Discard();db.ChangeTracker.AcceptAllChanges();s.TimeSlots.First().IsBlocked=true;c.Capture(db);c.CompleteSave();Assert.Equal("TimeSlot",Assert.Single(b.Pending).EntityName);Assert.Equal("40",b.Pending[0].EntityId);
    }
    [Fact]public void Discard_clears_unresolved_capture_after_rollback()
    {
        using var db=Db();db.Add(new User());var(c,b)=New();c.Capture(db);c.Discard();b.Discard();Assert.False(c.HasPending);Assert.Empty(b.Pending);
    }
}
