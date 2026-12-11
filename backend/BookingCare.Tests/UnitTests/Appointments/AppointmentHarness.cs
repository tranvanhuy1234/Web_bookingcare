using BookingCare.Application.Common;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Appointments;
using BookingCare.Application.Services.Users;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Tests.UnitTests.Schedules;
namespace BookingCare.Tests.UnitTests.Appointments;
public sealed class AppointmentFakeErrors : IAppointmentPersistenceErrors
{
    public string? Code;
    public string? ConflictCode(Exception error)=>Code;
}
public sealed class AppointmentHarness
{
    public FixedClock Time {get;}=new();
    public FakeWork Work {get;}=new();
    public AppointmentOptions Options {get;}=new();
    public ScheduleClock Clock {get;}
    public AppointmentFakeErrors Errors {get;}=new();
    public AppointmentService Service {get;}
    public TestAppointmentNotificationHandler Notices {get;}=new();
    public AppointmentBookingValidator Validator {get;}
    public AppointmentAccess Access {get;}
    public BookingPatient? Patient {get;set;}=new(11,10,"Synthetic Patient","0912345678",new(2000,1,1),Gender.Male,true,true,false,true);
    public Doctor Doctor {get;}=new(){Id=20,UserId=10,IsActive=true,ConsultationFee=200000};
    public User User {get;}=new(){Id=10,IsActive=true,FullName="Synthetic",UserRoles=new List<UserRole>{
        new(){Role=new(){Name="Patient"}},new(){Role=new(){Name="Doctor"}},new(){Role=new(){Name="Admin"}}}};
    public Appointment Old {get;}
    public Dictionary<int,TimeSlot> Slots {get;}=new();
    public List<Appointment> Added {get;}=[];
    public List<AppointmentStatusHistory> Histories {get;}=[];
    public List<byte[]> OriginalVersions {get;}=[];
    public List<string> Locks {get;}=[];
    public bool Eligible=true,SpecialtyActive=true,LinkActive=true,Occupied,Overlap,CodeCollision;
    public Exception? HistoryError;
    public AppointmentQueryParams? LastQuery;
    public static string Token=>ScheduleHarness.Token;
    public AppointmentHarness()
    {
        Clock=new(Time,new ScheduleOptions());
        Slots[40]=new(){Id=40,DoctorScheduleId=30,StartTime=new(8,0),EndTime=new(8,30),DoctorSchedule=new(){Id=30,DoctorId=20,WorkDate=new(2026,12,10),IsActive=true}};
        Slots[41]=new(){Id=41,DoctorScheduleId=31,StartTime=new(9,0),EndTime=new(9,30),DoctorSchedule=new(){Id=31,DoctorId=20,WorkDate=new(2026,12,11),IsActive=true}};
        Old=new(){Id=50,PatientId=11,DoctorId=20,SpecialtyId=1,TimeSlotId=40,TimeSlot=Slots[40],Status=AppointmentStatus.Confirmed,
            ConsultationFee=100000,Reason="Original reason",AppointmentCode="BC-20261210-ORIGINAL",RowVersion=ScheduleHarness.Version.ToArray()};
        var users=InterfaceFake.Create<IUserRepository>(out var u);u.Calls["GetWithRolesAsync"]=_=>Task.FromResult<User?>(User);
        u.Calls["LockAdministrationAsync"]=_=>{Locks.Add("Administration");return Task.CompletedTask;};
        var patientRepo=InterfaceFake.Create<IPatientRepository>(out var p);
        p.Calls["GetByUserIdAsync"]=_=>Task.FromResult<Patient?>(new(){Id=11,UserId=10,IsActive=true});
        p.Calls["GetBookingProfileAsync"]=_=>Task.FromResult(Patient);
        p.Calls["LockAsync"]=_=>{Locks.Add("Patient");return Task.CompletedTask;};
        var docs=InterfaceFake.Create<IDoctorRepository>(out var d);
        d.Calls["GetManagementAsync"]=_=>Task.FromResult<Doctor?>(Doctor);
        d.Calls["GetByUserIdAsync"]=_=>Task.FromResult<Doctor?>(Doctor);
        d.Calls["IsPublicEligibleAsync"]=_=>Task.FromResult(Eligible);
        d.Calls["GetLinksAsync"]=_=>Task.FromResult<IReadOnlyList<DoctorSpecialty>>([new(){DoctorId=20,SpecialtyId=1,IsActive=LinkActive,IsPrimary=true},new(){DoctorId=20,SpecialtyId=2,IsActive=LinkActive}]);
        d.Calls["LockAsync"]=_=>{Locks.Add("Doctor");return Task.CompletedTask;};
        var specs=InterfaceFake.Create<ISpecialtyRepository>(out var sp);
        sp.Calls["GetForManagementAsync"]=a=>Task.FromResult<Specialty?>(new(){Id=(int)a[0]!,IsActive=SpecialtyActive});
        sp.Calls["LockAsync"]=a=>{Locks.Add("Specialty"+a[0]);return Task.CompletedTask;};
        var scheds=InterfaceFake.Create<IDoctorScheduleRepository>(out var sc);
        sc.Calls["LockAsync"]=a=>{Locks.Add("Schedule"+a[0]);return Task.CompletedTask;};
        sc.Calls["GetByIdAsync"]=a=>Task.FromResult<DoctorSchedule?>(Slots.Values.First(t=>t.DoctorScheduleId==(int)a[0]!).DoctorSchedule);
        sc.Calls["Update"]=_=>null;
        var slots=InterfaceFake.Create<ITimeSlotRepository>(out var sl);
        sl.Calls["GetWithScheduleAsync"]=a=>Task.FromResult(Slots.GetValueOrDefault((int)a[0]!));
        var apps=InterfaceFake.Create<IAppointmentRepository>(out var ap);
        ap.Calls["LockAsync"]=_=>{Locks.Add("Appointment");return Task.CompletedTask;};
        ap.Calls["GetWorkflowAsync"]=a=>Task.FromResult<Appointment?>((int)a[0]! ==50?Old:Added.SingleOrDefault(x=>x.Id==(int)a[0]!));
        ap.Calls["CodeExistsAsync"]=_=>Task.FromResult(CodeCollision);
        ap.Calls["IsSlotOccupiedAsync"]=a=>Task.FromResult(Occupied || (int)a[0]! ==Old.TimeSlotId && (int?)a[1]!=Old.Id && ScheduleRules.Occupies(Old.Status));
        ap.Calls["HasOverlappingAppointmentAsync"]=_=>Task.FromResult(Overlap);
        ap.Calls["ExpectVersion"]=a=>{OriginalVersions.Add((byte[])a[1]!);return null;};
        ap.Calls["AddAsync"]=a=>{var x=(Appointment)a[0]!;x.Id=51+Added.Count;x.TimeSlot=Slots[x.TimeSlotId];x.RowVersion=ScheduleHarness.Version.ToArray();Added.Add(x);return Task.CompletedTask;};
        ap.Calls["GetSnapshotAsync"]=a=>Task.FromResult<AppointmentSnapshot?>(Snapshot((int)a[0]! ==50?Old:Added.Single(x=>x.Id==(int)a[0]!),(bool)a[1]!));
        ap.Calls["SearchManagementAsync"]=a=>{LastQuery=(AppointmentQueryParams)a[0]!;return Task.FromResult(new PagedResult<AppointmentSnapshot>([],LastQuery.Pagination,0));};
        var hs=InterfaceFake.Create<IAppointmentStatusHistoryRepository>(out var h);
        h.Calls["AddAsync"]=a=>{if(HistoryError is not null)throw HistoryError;Histories.Add((AppointmentStatusHistory)a[0]!);return Task.CompletedTask;};
        h.Calls["GetTimelineAsync"]=_=>Task.FromResult(new PagedResult<AppointmentHistoryDto>([],new(),0));
        var security=InterfaceFake.Create<IAuthSecurityStore>(out var sec);sec.Calls["LockUserAsync"]=_=>{Locks.Add("User");return Task.CompletedTask;};
        var current=InterfaceFake.Create<ICurrentUserService>(out var c);c.Calls["get_UserId"]=_=>(int?)10;
        var guard=new UserManagementGuard(users,security,current);
        Access=new(users,patientRepo,docs,specs,scheds,apps,security,guard,Work,Errors);
        Validator=new(patientRepo,docs,specs,slots,apps,Clock);
        Service=new(apps,hs,slots,scheds,Access,Validator,new AppointmentCodeGenerator(Options),new AppointmentStatusTransitionPolicy(),Clock,Time,Options,Work,Notices);
    }
    public CreateAppointmentRequest Request=>new(20,1,41,"Visit reason",Doctor.ConsultationFee);
    private AppointmentSnapshot Snapshot(Appointment a,bool include)=>new(){Id=a.Id,AppointmentCode=a.AppointmentCode,PatientId=a.PatientId,DoctorId=a.DoctorId,
        SpecialtyId=a.SpecialtyId,TimeSlotId=a.TimeSlotId,DoctorName="Synthetic Doctor",SpecialtyName="Synthetic Specialty",
        PatientName=include?"Synthetic Patient":null,WorkDate=a.TimeSlot.DoctorSchedule.WorkDate,StartTime=a.TimeSlot.StartTime,EndTime=a.TimeSlot.EndTime,Status=a.Status,
        ConsultationFee=a.ConsultationFee,Reason=a.Reason,CancellationReason=a.CancellationReason,RowVersion=a.RowVersion,
        ConfirmedAt=a.ConfirmedAt,CancelledAt=a.CancelledAt,CompletedAt=a.CompletedAt,RescheduledFromId=a.RescheduledFromId,RescheduledToId=a.Id==50?Added.FirstOrDefault(x=>x.RescheduledFromId==50)?.Id:null};
}
public sealed class TestAppointmentNotificationHandler : BookingCare.Application.Interfaces.Notifications.IAppointmentNotificationHandler
{
    public List<BookingCare.Application.DTOs.Notifications.AppointmentNoticeEvent> Events {get;}=[];
    public Exception? Error;
    public Task HandleAsync(BookingCare.Application.DTOs.Notifications.AppointmentNoticeEvent notice,CancellationToken ct=default)
    {if(Error is not null)throw Error;Events.Add(notice);return Task.CompletedTask;}
}
