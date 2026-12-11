using BookingCare.Application.Common;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Services.Reviews;
using BookingCare.Application.Services.Users;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Tests.UnitTests.Schedules;
namespace BookingCare.Tests.UnitTests.Reviews;
internal sealed class ReviewHarness
{
    public FixedClock Time=new();public FakeWork Work=new();public int CurrentId=10,Adds;public bool Active=true,PatientActive=true,DoctorActive=true,PublicEligible=true;
    public int PatientProfileId=11,DoctorProfileId=21;public string[] Roles=["Patient","Doctor","Admin"];
    public Review? Item;public ReviewQueryParams? LastQuery;public ReviewScope? LastScope;
    public List<string> Locks=[];public List<ReviewNoticeEvent> Events=[];public Exception? NotificationError;
    public IReviewRepository Reviews;public InterfaceFake Repository;public ReviewAccess Access;public ReviewService Service;
    public ReviewModerationService Moderation;public ReviewReplyService Replies;public RatingService Ratings;
    public ReviewAppointmentContext Context=>new(50,Status,11,10,PatientActive,"Synthetic private patient",21,20,"Synthetic doctor",null,"BC-UNIT","Synthetic specialty",DoctorActive);
    public AppointmentStatus Status=AppointmentStatus.Completed;
    public string Version=>ReviewVersion.Create(Item!);
    public ReviewHarness(bool existing=true)
    {
        if(existing)Item=new(){Id=100,AppointmentId=50,Rating=4,Comment="Original review",ModerationStatus=ReviewModerationStatus.Pending,CreatedAt=Time.Value.UtcDateTime.AddDays(-1)};
        Reviews=InterfaceFake.Create<IReviewRepository>(out Repository);
        Repository.Calls["GetAppointmentContextAsync"]=a=>Task.FromResult<ReviewAppointmentContext?>((int)a[0]! ==50?Context:null);
        Repository.Calls["GetByAppointmentIdAsync"]=a=>{Assert.Equal(50,a[0]);Assert.Equal(true,a[1]);return Task.FromResult(Item);};
        Repository.Calls["GetSnapshotAsync"]=a=>Task.FromResult(Snapshot((int)a[0]!, (ReviewScope)a[1]!));
        Repository.Calls["SearchReviewsAsync"]=a=>{LastScope=(ReviewScope)a[0]!;LastQuery=(ReviewQueryParams)a[1]!;return Task.FromResult(new PagedResult<ReviewSnapshot>([],LastQuery.Pagination,0));};
        Repository.Calls["GetRatingSummaryAsync"]=a=>Task.FromResult(new DoctorRatingSummaryDto((int)a[0]!,4.4,5,2,3,0,0,0));
        Repository.Calls["AddAsync"]=a=>{Item=(Review)a[0]!;Item.Id=100;Adds++;return Task.CompletedTask;};
        var appointments=InterfaceFake.Create<IAppointmentRepository>(out var ap);ap.Calls["LockAsync"]=a=>{Locks.Add("Appointment:"+a[0]);Assert.True(Work.HasActiveTransaction);return Task.CompletedTask;};
        var patients=InterfaceFake.Create<IPatientRepository>(out var p);
        p.Calls["GetByUserIdAsync"]=a=>Task.FromResult<Patient?>((int)a[0]! ==10?new(){Id=PatientProfileId,UserId=10,IsActive=PatientActive}:null);
        var doctors=InterfaceFake.Create<IDoctorRepository>(out var d);
        d.Calls["GetByUserIdAsync"]=a=>Task.FromResult<Doctor?>((int)a[0]! ==20?new(){Id=DoctorProfileId,UserId=20,IsActive=DoctorActive}:null);
        d.Calls["IsPublicEligibleAsync"]=_=>Task.FromResult(PublicEligible);
        var users=InterfaceFake.Create<IUserRepository>(out var u);u.Calls["GetWithRolesAsync"]=_=>Task.FromResult<User?>(new(){Id=CurrentId,IsActive=Active,UserRoles=Roles.Select(role=>new UserRole{Role=new(){Name=role}}).ToList()});
        u.Calls["LockAdministrationAsync"]=_=>{Locks.Add("Administration");return Task.CompletedTask;};
        var security=InterfaceFake.Create<IAuthSecurityStore>(out var sec);sec.Calls["LockUserAsync"]=a=>{Locks.Add("User:"+a[0]);return Task.CompletedTask;};
        var current=InterfaceFake.Create<ICurrentUserService>(out var c);c.Calls["get_UserId"]=_=>(int?)CurrentId;
        var errors=InterfaceFake.Create<IReviewPersistenceErrors>(out var e);e.Calls["ConflictCode"]=_=>(string?)null;
        var notices=InterfaceFake.Create<IReviewNotificationHandler>(out var n);n.Calls["HandleAsync"]=a=>{Assert.True(Work.HasActiveTransaction);Assert.Equal(1,Work.Saves);if(NotificationError is not null)throw NotificationError;Events.Add((ReviewNoticeEvent)a[0]!);return Task.CompletedTask;};
        Access=new(Reviews,appointments,patients,doctors,users,security,new(users,security,current),Work,errors,notices,new(Time,new()),Time);
        Service=new(Reviews,doctors,Access);Moderation=new(Access,new());Replies=new(Access);Ratings=new(Reviews,doctors,Access);
    }
    private ReviewSnapshot? Snapshot(int id,ReviewScope scope)
    {
        if(Item is null||Item.Id!=id)return null;
        if(scope.Audience==ReviewAudience.Patient&&scope.ProfileId!=Context.PatientId ||
            scope.Audience==ReviewAudience.Doctor&&(scope.ProfileId!=Context.DoctorId||Item.IsDeleted||Item.ModerationStatus!=ReviewModerationStatus.Published))return null;
        return new(Item,Context);
    }
    public void Published(){Item!.ModerationStatus=ReviewModerationStatus.Published;Item.ModeratedByUserId=30;Item.ModeratedAt=Time.Value.UtcDateTime.AddHours(-1);}
}
