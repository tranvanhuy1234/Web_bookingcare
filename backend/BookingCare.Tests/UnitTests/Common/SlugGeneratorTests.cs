using BookingCare.Application.Common;
using BookingCare.Application.Exceptions;
using BookingCare.Application.DTOs.Specialties;
using BookingCare.Application.Validators.Specialties;
using BookingCare.Application.Mappings;
using BookingCare.Domain.Entities;
namespace BookingCare.Tests.UnitTests.Common;
public sealed class SlugGeneratorTests
{
    [Theory]
    [InlineData("Tim mạch","tim-mach")]
    [InlineData(" Cơ   xương khớp ","co-xuong-khop")]
    [InlineData("ĐIỀU TRỊ ĐAU","dieu-tri-dau")]
    [InlineData("Tai/Mũi---Họng!","tai-mui-hong")]
    [InlineData("Răng Hàm Mặt","rang-ham-mat")]
    public void Vietnamese_slug_is_stable(string name,string expected)
    {
        var generator=new SlugGenerator();
        Assert.Equal(expected,generator.Generate(name));
        Assert.Equal(generator.Generate(name),generator.Generate(name.Normalize(System.Text.NormalizationForm.FormD)));
    }
    [Theory] [InlineData("")] [InlineData("   ")] [InlineData("!!!")] [InlineData("中文")]
    public void Reject_empty_slug(string value)=>Assert.Throws<ValidationException>(()=>new SlugGenerator().Generate(value));
    [Fact] public void Length_is_bounded()=>Assert.Equal(150,new SlugGenerator().Generate(new string('a',200)).Length);
    [Fact] public void Mapping_preserves_slug_image_and_security_state()
    {
        var s=new Specialty{Slug="old-url",ImageUrl="/old.png",IsActive=false,IsDeleted=true};
        SpecialtyMappings.Apply(s,new(" Tên mới ","   "));
        Assert.Equal("Tên mới",s.Name);Assert.Null(s.Description);Assert.Equal("old-url",s.Slug);
        Assert.Equal("/old.png",s.ImageUrl);Assert.False(s.IsActive);Assert.True(s.IsDeleted);
    }
    [Theory] [InlineData(101,0)] [InlineData(10,2001)] [InlineData(0,0)]
    public void Validator_rejects_invalid_lengths(int nameLength,int descriptionLength)=>
        Assert.Throws<ValidationException>(()=>SpecialtyValidator.Validate(new CreateSpecialtyRequest(new string('a',nameLength),new string('b',descriptionLength))));
}

