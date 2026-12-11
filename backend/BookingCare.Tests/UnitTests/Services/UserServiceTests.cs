using BookingCare.Application.DTOs.Users;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Mappings;
using BookingCare.Application.Validators.Users;
using BookingCare.Domain.Entities;
namespace BookingCare.Tests.UnitTests.Services;
public sealed class UserServiceTests
{
    [Theory] [InlineData("")] [InlineData(" ")]
    public void Reject_blank_names(string name)=>Assert.Throws<ValidationException>(()=>UpdateProfileValidator.Validate(new(name,null)));
    [Fact] public void Reject_long_names()=>Assert.Throws<ValidationException>(()=>UpdateProfileValidator.Validate(new(new string('a',101),null)));
    [Fact] public void Mapping_preserves_security_properties()
    {
        var u=new User{Email="synthetic@example.invalid",PasswordHash="synthetic-hash",IsActive=false,IsEmailVerified=false,IsDeleted=true};
        UserMappings.Apply(u,new(" Nguyễn Ánh "," 0912345678 "));
        Assert.Equal("Nguyễn Ánh",u.FullName);Assert.Equal("0912345678",u.PhoneNumber);
        Assert.Equal("synthetic-hash",u.PasswordHash);Assert.False(u.IsActive);Assert.False(u.IsEmailVerified);Assert.True(u.IsDeleted);
    }
}

