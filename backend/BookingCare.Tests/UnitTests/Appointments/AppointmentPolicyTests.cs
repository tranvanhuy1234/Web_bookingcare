using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Appointments;
using BookingCare.Domain.Enums;
namespace BookingCare.Tests.UnitTests.Appointments;
public sealed class AppointmentPolicyTests
{
    public static IEnumerable<object[]> Transitions()
    {
        var allowed=new HashSet<(AppointmentStatus,AppointmentStatus)>{
            (AppointmentStatus.Pending,AppointmentStatus.Confirmed),(AppointmentStatus.Pending,AppointmentStatus.Rejected),(AppointmentStatus.Pending,AppointmentStatus.Cancelled),
            (AppointmentStatus.Confirmed,AppointmentStatus.Completed),(AppointmentStatus.Confirmed,AppointmentStatus.Cancelled),(AppointmentStatus.Confirmed,AppointmentStatus.NoShow),(AppointmentStatus.Confirmed,AppointmentStatus.Rescheduled)};
        foreach(var from in Enum.GetValues<AppointmentStatus>())foreach(var to in Enum.GetValues<AppointmentStatus>())yield return [from,to,allowed.Contains((from,to))];
    }
    [Theory,MemberData(nameof(Transitions))] public void State_matrix(AppointmentStatus from,AppointmentStatus to,bool expected)=>
        Assert.Equal(expected,new AppointmentStatusTransitionPolicy().CanTransition(from,to));
    [Fact] public void Fee_confirmation_is_required_even_when_free()
    {
        var jsonOptions=new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        Assert.Throws<System.Text.Json.JsonException>(()=>System.Text.Json.JsonSerializer.Deserialize<CreateAppointmentRequest>(
            """{"doctorId":20,"specialtyId":1,"timeSlotId":41,"reason":null}""",jsonOptions));
        var request=System.Text.Json.JsonSerializer.Deserialize<CreateAppointmentRequest>(
            """{"doctorId":20,"specialtyId":1,"timeSlotId":41,"reason":null,"expectedConsultationFee":0}""",jsonOptions);
        Assert.Equal(0,request!.ExpectedConsultationFee);
    }
    [Fact] public void Code_date_is_invariant_under_non_gregorian_server_culture()
    {
        var previous=System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture=new System.Globalization.CultureInfo("th-TH");
            Assert.StartsWith("BC-20261215-",new AppointmentCodeGenerator(new()).Generate(new(2026,12,15)));
        }
        finally{System.Globalization.CultureInfo.CurrentCulture=previous;}
    }
    [Fact] public void Codes_use_clinic_date_and_fit_schema()
    {
        var g=new AppointmentCodeGenerator(new());
        for(var i=0;i<32;i++)Assert.Matches("^BC-20261215-[A-Z0-9]{8}$",g.Generate(new(2026,12,15)));
        var longest=new AppointmentCodeGenerator(new(){AppointmentCodePrefix="ABCDEFGHIJKL"}).Generate(new(2026,12,15));
        Assert.Equal(30,longest.Length);
    }
    [Theory] [InlineData(120,true)] [InlineData(121,true)] [InlineData(119,false)] [InlineData(0,false)]
    public void Patient_deadline_exact_boundary(int minutes,bool expected)
    {
        var now=new DateTime(2026,12,9,0,0,0,DateTimeKind.Utc);var start=now.AddMinutes(minutes);
        Assert.Equal(expected,AppointmentRules.CanCancel(AppointmentActor.Patient,AppointmentStatus.Confirmed,now,start,new()));
        Assert.Equal(expected,AppointmentRules.CanReschedule(AppointmentActor.Patient,AppointmentStatus.Confirmed,now,start,new()));
    }
    [Fact] public void Zero_configured_deadline_still_cannot_cancel_at_start()
    {
        var now=new DateTime(2026,12,9,0,0,0,DateTimeKind.Utc);
        Assert.False(AppointmentRules.CanCancel(AppointmentActor.Patient,AppointmentStatus.Pending,now,now,new(){PatientCancellationDeadlineHours=0}));
    }
    [Fact] public void Manager_overdue_pending_resolution_and_confirmed_start_guard()
    {
        var now=DateTime.UtcNow;
        Assert.True(AppointmentRules.CanCancel(AppointmentActor.Admin,AppointmentStatus.Pending,now,now.AddDays(-1),new()));
        Assert.False(AppointmentRules.CanCancel(AppointmentActor.Admin,AppointmentStatus.Confirmed,now,now,new()));
        Assert.False(AppointmentRules.CanReschedule(AppointmentActor.Doctor,AppointmentStatus.Confirmed,now,now.AddDays(1),new()));
    }
    [Theory] [InlineData("name")] [InlineData("phone")] [InlineData("birth")] [InlineData("gender")]
    public void Missing_profile_fields_reported(string field)
    {
        var h=new AppointmentHarness();var p=h.Patient!;
        p=field switch{"name"=>p with{FullName=""},"phone"=>p with{PhoneNumber=null},"birth"=>p with{DateOfBirth=null},_=>p with{Gender=null}};
        var e=Assert.Throws<AppointmentConflictException>(()=>AppointmentRules.Patient(p,new(2026,12,9)));
        Assert.Equal("PATIENT_PROFILE_INCOMPLETE",e.ErrorCode);Assert.NotEmpty((List<string>)e.Extensions["missingFields"]);
    }
    [Fact] public void Gender_zero_valid_and_address_avatar_not_required()
    { var h=new AppointmentHarness();AppointmentRules.Patient(h.Patient,new(2026,12,9)); }
    [Theory] [InlineData("inactive")] [InlineData("user")] [InlineData("role")] [InlineData("deleted")]
    public void Ineligible_profile_rejected(string state)
    {
        var p=new AppointmentHarness().Patient!;
        p=state switch{"inactive"=>p with{IsActive=false},"user"=>p with{UserIsActive=false},"role"=>p with{HasPatientRole=false},_=>p with{UserIsDeleted=true}};
        Assert.Throws<ConflictException>(()=>AppointmentRules.Patient(p,new(2026,12,9)));
    }
}
