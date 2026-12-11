using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Mappings;
using BookingCare.Application.Validators.Profiles;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
namespace BookingCare.Tests.UnitTests.Profiles;
public sealed class ProfileTests
{
    [Theory] [InlineData(-1,0)] [InlineData(81,0)] [InlineData(2,-1)] [InlineData(2,1.123)]
    public void Doctor_validation(int years,decimal fee)=>Assert.Throws<ValidationException>(()=>ProfileValidator.Doctor(new("BS",years,null,fee)));
    [Fact] public void Duplicate_or_missing_primary_rejected()
    {
        Assert.Throws<ValidationException>(()=>ProfileValidator.Specialties([1,1],1));
        Assert.Throws<ValidationException>(()=>ProfileValidator.Specialties([1,2],3));
        Assert.Throws<ValidationException>(()=>ProfileValidator.Patient(new(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),null,null)));
        Assert.Throws<ValidationException>(()=>ProfileValidator.Patient(new(null,(Gender)99,null)));
    }
    [Theory] [InlineData(2000,6,1,2025,5,31,24)] [InlineData(2000,6,1,2025,6,1,25)] [InlineData(2000,2,29,2025,2,28,24)]
    public void Age_boundaries(int year,int month,int day,int ty,int tm,int td,int expected)=>Assert.Equal(expected,ProfileCalculations.Age(new(year,month,day),new(ty,tm,td)));
    [Fact] public void Completion_is_derived_and_gender_zero_counts()
    {
        Assert.Equal(33,ProfileCalculations.Completion("Name","synthetic@example.invalid",null,null,null,null));
        Assert.Equal(100,ProfileCalculations.Completion("Name","synthetic@example.invalid","0123456789",new(2000,1,1),(Gender)0,"Địa chỉ"));
    }
    [Fact] public void Mapping_does_not_change_ids_status_or_other_fields()
    {
        var d=new Doctor{UserId=7,LicenseNumber="keep",IsActive=false,IsDeleted=true};
        ProfileMappings.Apply(d,new(" BS ",3," Tiểu sử ",123m));
        Assert.Equal(7,d.UserId);Assert.False(d.IsActive);Assert.True(d.IsDeleted);Assert.Equal("keep",d.LicenseNumber);
        var p=new Patient{UserId=7,IsActive=false,EmergencyContactName="keep"};
        ProfileMappings.Apply(p,new(new(2000,1,1),(Gender)0," Address "));
        Assert.Equal(7,p.UserId);Assert.False(p.IsActive);Assert.Equal("keep",p.EmergencyContactName);
    }
}

