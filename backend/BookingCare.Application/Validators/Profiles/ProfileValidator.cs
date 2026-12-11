using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Validators.Profiles;
public static class ProfileValidator
{
    public static void Doctor(DoctorFields p)
    {
        if(p.Qualification?.Length>100 || p.ExperienceYears is <0 or >80 ||
            p.ConsultationFee<0 || p.ConsultationFee>9999999999999999.99m || decimal.Round(p.ConsultationFee,2)!=p.ConsultationFee ||
            p.Biography?.Length>10000)
            throw new ValidationException("Bằng cấp tối đa100 ký tự, kinh nghiệm0–80, giá không âm/tối đa2 số lẻ, tiểu sử tối đa10000 ký tự.");
    }
    public static void Specialties(int[] ids,int primary)
    {
        if(ids.Length is <1 or >100 || ids.Any(id=>id<=0) || ids.Distinct().Count()!=ids.Length || !ids.Contains(primary))
            throw new ValidationException("Chọn chuyên khoa không trùng và một chuyên khoa chính thuộc danh sách.");
    }
    public static void Patient(UpdatePatientRequest p)
    {
        if(p.DateOfBirth>DateOnly.FromDateTime(DateTime.UtcNow) || p.Gender.HasValue && !Enum.IsDefined(p.Gender.Value) || p.Address?.Length>500)
            throw new ValidationException("Ngày sinh không được ở tương lai, giới tính hợp lệ, địa chỉ tối đa500 ký tự.");
    }
    public static void DoctorQuery(DoctorQuery q)
    {
        if(q.Name?.Length>100 || q.SpecialtyId<=0 || q.MinFee<0 || q.MaxFee<0 || q.MinFee>q.MaxFee ||
            q.MinExperienceYears<0 || q.MinExperienceYears>80 || q.MaxExperienceYears>80 || q.MaxExperienceYears<0 || q.MinExperienceYears>q.MaxExperienceYears ||
            !new[]{"name","fee","consultationfee","experience","experienceyears","createdat","rating","reviewcount"}.Contains(q.SortBy.ToLowerInvariant()) ||
            !new[]{"ASC","DESC"}.Contains(q.SortDirection.ToUpperInvariant()))
            throw new ValidationException("Bộ lọc bác sĩ không hợp lệ.");
    }
    public static void PatientQuery(PatientQuery q)
    {
        if(q.Term?.Length>200 || q.Gender.HasValue && !Enum.IsDefined(q.Gender.Value) ||
            q.MinAge<0 || q.MinAge>150 || q.MaxAge>150 || q.MaxAge<0 || q.MinAge>q.MaxAge ||
            !new[]{"name","dateofbirth","createdat"}.Contains(q.SortBy.ToLowerInvariant()) ||
            !new[]{"ASC","DESC"}.Contains(q.SortDirection.ToUpperInvariant()))
            throw new ValidationException("Bộ lọc bệnh nhân không hợp lệ.");
    }
}

