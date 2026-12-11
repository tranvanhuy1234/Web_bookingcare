using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Schedules;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Options;
using BookingCare.Domain.Enums;
namespace BookingCare.Tests.UnitTests.Schedules;

public sealed class TimeSlotGeneratorTests
{
    private readonly TimeSlotGenerator generator = new(new ScheduleOptions());
    [Fact] public void Seven_slots_and_break_preserved()
    {
        Assert.Equal(7, generator.Generate([new(new(8,0),new(11,30))]).Count);
        var slots = generator.Generate([new(new(13,30),new(17,0)), new(new(8,0),new(11,30))]);
        Assert.Equal(14, slots.Count); Assert.Equal(new TimeOnly(13,30), slots[7].StartTime);
    }
    [Theory]
    [InlineData(8,0,8,0)] [InlineData(10,0,8,0)] [InlineData(8,15,9,0)] [InlineData(8,0,9,15)] [InlineData(5,30,8,0)] [InlineData(21,30,22,30)] [InlineData(23,0,1,0)]
    public void Invalid_ranges_rejected(int sh,int sm,int eh,int em) =>
        Assert.Throws<ValidationException>(() => generator.Generate([new(new(sh,sm),new(eh,em))]));
    [Theory] [InlineData(8,11,10,12)] [InlineData(8,11,8,11)] [InlineData(8,12,9,10)]
    public void Overlap_rejected(int a,int b,int c,int d) =>
        Assert.Throws<ValidationException>(() => generator.Generate([new(new(a,0),new(b,0)),new(new(c,0),new(d,0))]));
    [Fact] public void Adjacent_ranges_valid() => Assert.Equal(8, generator.Generate([new(new(8,0),new(10,0)),new(new(10,0),new(12,0))]).Count);
    [Fact] public void Empty_and_subsecond_rejected()
    {
        Assert.Throws<ValidationException>(() => generator.Generate([]));
        Assert.Throws<ValidationException>(() => generator.Generate([new(new TimeOnly(8,0).Add(TimeSpan.FromTicks(1)),new(9,0))]));
    }
    [Theory] [InlineData("2026-12-08T17:00:00Z",9,0)] [InlineData("2026-12-08T16:59:59Z",8,23)]
    public void Vietnam_day_boundary(string instant,int day,int hour)
    {
        var t = new FixedClock { Value = DateTimeOffset.Parse(instant) }; var c = new ScheduleClock(t,new());
        Assert.Equal(day,c.Now.Date.Day); Assert.Equal(hour,c.Now.Time.Hour);
    }
    [Fact] public void Exact_start_is_expired()
    { var c = new ScheduleClock(new FixedClock(),new()); Assert.False(c.IsFuture(new(2026,12,9),new(7,0))); Assert.True(c.IsFuture(new(2026,12,9),new(7,30))); }
    [Theory] [InlineData(AppointmentStatus.Pending,true)] [InlineData(AppointmentStatus.Confirmed,true)] [InlineData(AppointmentStatus.Completed,true)] [InlineData(AppointmentStatus.NoShow,true)] [InlineData(AppointmentStatus.Cancelled,false)] [InlineData(AppointmentStatus.Rejected,false)] [InlineData(AppointmentStatus.Rescheduled,false)]
    public void Occupancy_policy(AppointmentStatus status,bool expected) => Assert.Equal(expected,ScheduleRules.Occupies(status));
    [Theory] [InlineData(true,true,true,false,"Booked")] [InlineData(false,true,true,false,"Expired")] [InlineData(false,false,true,false,"Blocked")] [InlineData(false,false,false,false,"Unavailable")] [InlineData(false,false,false,true,"Available")]
    public void Status_precedence(bool booked,bool expired,bool blocked,bool eligible,string expected) => Assert.Equal(expected,ScheduleRules.Status(booked,expired,blocked,eligible));
    [Theory] [InlineData("")] [InlineData("not base64")] [InlineData("AQ==")]
    public void Invalid_version_rejected(string value) => Assert.Throws<ValidationException>(()=>ScheduleRules.Version(value));
    [Fact] public void Invalid_options_rejected() { Assert.True(new ScheduleOptions().IsValid()); Assert.False(new ScheduleOptions { ClinicTimeZone="missing-zone" }.IsValid()); Assert.False(new ScheduleOptions { MaxBatchDays=32 }.IsValid()); }
}
