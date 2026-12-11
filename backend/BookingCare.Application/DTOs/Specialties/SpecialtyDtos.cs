namespace BookingCare.Application.DTOs.Specialties;

public record CreateSpecialtyRequest(string Name, string? Description);
public sealed record UpdateSpecialtyRequest(string Name, string? Description) : CreateSpecialtyRequest(Name, Description);
public sealed record SpecialtyDto(int Id, string Name, string Slug, string? ImageUrl, int DoctorCount);
public sealed record SpecialtyDetailDto(int Id, string Name, string Slug, string? Description, string? ImageUrl, int DoctorCount);
public sealed record AdminSpecialtyDto(int Id, string Name, string Slug, string? ImageUrl, int DoctorCount,
    int ActiveDoctorCount, bool IsActive, bool IsDeleted, DateTime CreatedAt);
public sealed record AdminSpecialtyDetailDto
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string Slug { get; init; } = "";
    public string? Description { get; init; }
    public string? ImageUrl { get; init; }
    public int DoctorCount { get; init; }
    public int ActiveDoctorCount { get; init; }
    public bool IsActive { get; init; }
    public bool IsDeleted { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public DateTime? DeletedAt { get; init; }
}
public sealed record SpecialtyImageResponse(string? ImageUrl);

