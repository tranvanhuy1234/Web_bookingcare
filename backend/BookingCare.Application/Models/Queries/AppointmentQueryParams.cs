using BookingCare.Application.Common.Pagination;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Models.Queries;
public sealed record AppointmentQueryParams(PaginationParams Pagination)
{
    public string? Keyword { get; init; }
    public int? PatientId { get; init; }
    public int? DoctorId { get; init; }
    public int? SpecialtyId { get; init; }
    public AppointmentStatus? Status { get; init; }
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
    public bool Upcoming { get; init; }
    public bool History { get; init; }
    public decimal? MinFee { get; init; }
    public decimal? MaxFee { get; init; }
    public string SortBy { get; init; } = "AppointmentDate";
    public string SortDirection { get; init; } = "DESC";
}
