using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using BookingCare.Application.Constants;
using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Models.Auditing;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Auditing;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
namespace BookingCare.Infrastructure.Auditing;
public sealed class AuditEntryCollector(IAuditEventBuffer writer,AuditOptions options):IAuditEntryCollector
{
    private sealed record Pending(EntityEntry Entry,string Entity,string Action,string? Old,Dictionary<string,object?>? Next,string[] GeneratedFields);
    private readonly List<Pending> pending=[];
    private static readonly JsonSerializerOptions Json=new(){Converters={new JsonStringEnumConverter()}};
    public bool HasPending=>pending.Count>0;
    public void Capture(DbContext db)
    {
        if(pending.Count!=0)throw new InvalidOperationException("Previous audit entries not completed.");
        db.ChangeTracker.DetectChanges();
        var entries=db.ChangeTracker.Entries().ToArray();
        if(entries.Any(e=>e.Entity is AuditLog&&e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("AuditLog is append-only.");
        if(!options.Enabled)return;
        foreach(var e in entries)
        {
            if(e.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))continue;
            var name=e.Metadata.ClrType.Name;
            if(!AuditFieldPolicy.Models.ContainsKey(name))continue;
            if(e.Entity is Notification n&&(e.State!=EntityState.Added||n.Type==NotificationType.NewMessage))continue;
            if(e.Entity is TimeSlot slot&&e.State==EntityState.Added&&slot.DoctorSchedule is not null&&db.Entry(slot.DoctorSchedule).State==EntityState.Added)continue;
            var unknown=db is AppDbContext app&&app.AuditUnknownOriginals.Contains(e.Entity);
            bool Changed(string field)=>e.Metadata.FindProperty(field) is not null&&(e.State!=EntityState.Modified||
                e.Property(field).IsModified&&(unknown||!Equals(e.Property(field).OriginalValue,e.Property(field).CurrentValue)));
            var fields=AuditFieldPolicy.For(name).Where(Changed).ToArray();
            var markers=AuditFieldPolicy.NamesOnly(name).Where(Changed).ToArray();
            if(fields.Length==0&&markers.Length==0&&e.State==EntityState.Modified)continue;
            Dictionary<string,object?> Values(bool original)
            {
                var values=fields.ToDictionary(f=>f,f=>original?e.Property(f).OriginalValue:e.Property(f).CurrentValue);
                if(markers.Length>0)values["ChangedFields"]=markers;
                if(unknown)values["OriginalUnavailable"]=true;
                if(!original&&e.Entity is DoctorSchedule schedule&&e.State==EntityState.Added)
                    values["SlotCount"]=entries.Count(x=>x.State==EntityState.Added&&x.Entity is TimeSlot s&&ReferenceEquals(s.DoctorSchedule,schedule));
                return values;
            }
            var action=e.State==EntityState.Added?AuditActions.Created:e.State==EntityState.Deleted?AuditActions.Deleted:AuditActions.Updated;
            if(e.Entity is UserRole)action=e.State==EntityState.Deleted?AuditActions.RoleRemoved:AuditActions.RoleAssigned;
            if(e.Entity is Appointment&&e.State==EntityState.Added)action=AuditActions.AppointmentCreated;
            if(e.State==EntityState.Modified&&!unknown)
            {
                if(Changed("IsDeleted"))action=e.Property("IsDeleted").CurrentValue is true?AuditActions.SoftDeleted:AuditActions.Restored;
                else if(Changed("IsActive"))action=e.Property("IsActive").CurrentValue is true?AuditActions.Activated:AuditActions.Deactivated;
                else if(e.Entity is User&&Changed("LockoutEnd"))action=e.Property("LockoutEnd").CurrentValue is null?AuditActions.Unlocked:AuditActions.Locked;
                else if(e.Entity is Appointment&&Changed("Status"))action=(AppointmentStatus)e.Property("Status").CurrentValue! switch{
                    AppointmentStatus.Cancelled=>AuditActions.Cancelled,AppointmentStatus.Rescheduled=>AuditActions.Rescheduled,_=>AuditActions.StatusChanged};
                else if(e.Entity is Review&&Changed("ModerationStatus"))action=(ReviewModerationStatus)e.Property("ModerationStatus").CurrentValue! switch{
                    ReviewModerationStatus.Published=>AuditActions.Published,ReviewModerationStatus.Rejected=>AuditActions.Rejected,ReviewModerationStatus.Hidden=>AuditActions.Hidden,_=>AuditActions.Updated};
            }
            action=writer.Description(e.Entity)??action;
            var old=e.State==EntityState.Added||unknown?null:JsonSerializer.Serialize(Values(true),Json);
            var next=e.State==EntityState.Deleted?null:Values(false);
            var generated=fields.Where(f=>e.Property(f).IsTemporary).ToArray();
            pending.Add(new(e,name,action,old,next,generated));
        }
    }
    public void CompleteSave()
    {
        foreach(var p in pending)
        {
            var key=p.Entry.Metadata.FindPrimaryKey()!;
            var values=key.Properties.Select(k=>p.Entry.Property(k.Name)).ToArray();
            if(values.Any(v=>v.IsTemporary||v.CurrentValue is null||v.CurrentValue is int i&&i<=0||v.CurrentValue is long l&&l<=0))
                throw new InvalidOperationException("Audit identity unresolved.");
            var id=values.Length==1?Convert.ToString(values[0].CurrentValue,CultureInfo.InvariantCulture):
                string.Join("|",values.Select(v=>v.Metadata.Name+":"+Convert.ToString(v.CurrentValue,CultureInfo.InvariantCulture)));
            if(p.Next is not null)foreach(var field in p.GeneratedFields){var value=p.Entry.Property(field);if(value.IsTemporary)throw new InvalidOperationException("Audit relationship identity unresolved.");p.Next[field]=value.CurrentValue;}
            writer.Stage(new(p.Action,p.Entity,id,p.Old,p.Next is null?null:JsonSerializer.Serialize(p.Next,Json)));
        }
        pending.Clear();
    }
    public void Discard()=>pending.Clear();
}
