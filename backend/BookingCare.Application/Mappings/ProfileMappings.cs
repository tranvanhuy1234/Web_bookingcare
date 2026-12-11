using BookingCare.Application.DTOs.Profiles;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Mappings;
public static class ProfileMappings
{
    public static string? Optional(string? value)=>string.IsNullOrWhiteSpace(value)?null:value.Trim();
    public static void Apply(Doctor d,DoctorFields p)
    { d.Qualification=Optional(p.Qualification);d.ExperienceYears=p.ExperienceYears;d.Biography=Optional(p.Biography);d.ConsultationFee=p.ConsultationFee; }
    public static void Apply(Patient p,UpdatePatientRequest request)
    { p.DateOfBirth=request.DateOfBirth;p.Gender=request.Gender;p.Address=Optional(request.Address); }
}

