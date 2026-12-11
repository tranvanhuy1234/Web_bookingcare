using BookingCare.Application.DTOs.Specialties;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Mappings;
public static class SpecialtyMappings
{
    public static void Apply(Specialty entity, CreateSpecialtyRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        // Slug, image and status are deliberately not assigned here.
    }
}

