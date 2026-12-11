using BookingCare.Domain.Enums;
namespace BookingCare.Application.DTOs.Profiles;
public sealed record AccountProfileRequest(string FullName,string Email,string? PhoneNumber,string Password,string ConfirmPassword);
public sealed record DoctorFields(string? Qualification,int ExperienceYears,string? Biography,decimal ConsultationFee);
public sealed record CreateDoctorRequest(AccountProfileRequest Account,DoctorFields Profile,int[] SpecialtyIds,int PrimarySpecialtyId);
public sealed record CreateDoctorFromUserRequest(DoctorFields Profile,int[] SpecialtyIds,int PrimarySpecialtyId);
public sealed record UpdateDoctorBiographyRequest(string? Biography);
public sealed record AssignDoctorSpecialtyRequest(int SpecialtyId);
public sealed record UpdatePatientRequest(DateOnly? DateOfBirth,Gender? Gender,string? Address);
public sealed record CreatePatientRequest(AccountProfileRequest Account,UpdatePatientRequest Profile);
public sealed record ProfileCreatedResponse(int Id,int UserId,bool RoleAdded);
public sealed record PublicDoctorSpecialtyDto(int Id,string Name,string Slug,bool IsPrimary);
public sealed record DoctorSpecialtyDto(int Id,string Name,string Slug,bool IsPrimary,bool IsActive,bool SpecialtyIsActive,bool SpecialtyIsDeleted);
public sealed record DoctorDto(int DoctorId,string FullName,string? AvatarUrl,string? Qualification,int ExperienceYears,
    string? Biography,decimal ConsultationFee,IReadOnlyList<PublicDoctorSpecialtyDto> Specialties,double? AverageRating=null,int TotalReviews=0)
{
    public PublicDoctorSpecialtyDto? PrimarySpecialty => Specialties.SingleOrDefault(s=>s.IsPrimary);
}
public sealed record DoctorProfileDto
{
    public int Id {get;init;}
    public int UserId {get;init;}
    public string FullName {get;init;}="";
    public string Email {get;init;}="";
    public string? PhoneNumber {get;init;}
    public string? AvatarUrl {get;init;}
    public string? Qualification {get;init;}
    public int ExperienceYears {get;init;}
    public string? Biography {get;init;}
    public decimal ConsultationFee {get;init;}
    public bool IsActive {get;init;}
    public bool IsDeleted {get;init;}
    public bool UserIsActive {get;init;}
    public bool UserIsDeleted {get;init;}
    public DateTime CreatedAt {get;init;}
    public DateTime? UpdatedAt {get;init;}
    public DateTime? DeletedAt {get;init;}
    public IReadOnlyList<DoctorSpecialtyDto> Specialties {get;init;}=[];
}
public sealed record PatientProfileDto
{
    public int Id {get;init;}
    public int UserId {get;init;}
    public string FullName {get;init;}="";
    public string Email {get;init;}="";
    public string? PhoneNumber {get;init;}
    public string? AvatarUrl {get;init;}
    public DateOnly? DateOfBirth {get;init;}
    public Gender? Gender {get;init;}
    public string? Address {get;init;}
    public bool IsActive {get;init;}
    public bool UserIsActive {get;init;}
    public bool UserIsDeleted {get;init;}
    public DateTime CreatedAt {get;init;}
    public DateTime? UpdatedAt {get;init;}
    public int? Age => DateOfBirth is {} birth ? ProfileCalculations.Age(birth,DateOnly.FromDateTime(DateTime.UtcNow)) : null;
    public int ProfileCompletionPercentage => ProfileCalculations.Completion(FullName,Email,PhoneNumber,DateOfBirth,Gender,Address);
}
public static class ProfileCalculations
{
    public static int Age(DateOnly birth,DateOnly today)
    {
        var years=today.Year-birth.Year;
        return birth>today.AddYears(-years) ? years-1 : years;
    }
    public static int Completion(string name,string email,string? phone,DateOnly? birth,Gender? gender,string? address)
    {
        var count=new[]{!string.IsNullOrWhiteSpace(name),!string.IsNullOrWhiteSpace(email),!string.IsNullOrWhiteSpace(phone),
            birth.HasValue,gender.HasValue,!string.IsNullOrWhiteSpace(address)}.Count(x=>x);
        return (int)Math.Round(count*100m/6,MidpointRounding.AwayFromZero);
    }
}

