using BookingCare.Application.Common.Pagination;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Models.Queries;

public sealed record UserQuery(PaginationParams Pagination, string? Term = null, bool? IsActive = null, string? Role = null, bool IncludeDeleted = false)
{
    public int? RoleId { get; init; }
    public bool? IsLocked { get; init; }
    public bool IsDeleted { get; init; }
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public string SortBy { get; init; } = "CreatedAt";
    public string SortDirection { get; init; } = "DESC";
}
public enum DoctorSort { Name, FeeAscending, FeeDescending, ExperienceDescending }
public sealed record DoctorQuery(PaginationParams Pagination, string? Name = null, int? SpecialtyId = null,
    decimal? MinFee = null, decimal? MaxFee = null, int? MinExperienceYears = null,
    bool? IsActive = true, DoctorSort Sort = DoctorSort.Name, bool IncludeDeleted = false)
{
    public int? MaxExperienceYears {get;init;}
    public bool IsDeleted {get;init;}
    public string SortBy {get;init;} = "Name";
    public string SortDirection {get;init;} = "ASC";
}
public sealed record PatientQuery(PaginationParams Pagination, string? Term = null, bool? IsActive = null, bool IncludeDeletedUsers = false)
{
    public Gender? Gender {get;init;}
    public int? MinAge {get;init;}
    public int? MaxAge {get;init;}
    public string SortBy {get;init;} = "Name";
    public string SortDirection {get;init;} = "ASC";
}
public enum AppointmentSort { WorkDateAscending, WorkDateDescending, CreatedAtDescending }
public sealed record AppointmentQuery(PaginationParams Pagination, int? PatientId = null, int? DoctorId = null,
    int? SpecialtyId = null, AppointmentStatus? Status = null, DateOnly? FromDate = null,
    DateOnly? ToDate = null, AppointmentSort Sort = AppointmentSort.WorkDateDescending);
public sealed record AuditLogQuery(PaginationParams Pagination, int? UserId = null, string? Action = null,
    string? EntityName = null, string? EntityId = null, DateTime? FromUtc = null, DateTime? ToUtc = null, bool? IsSuccess = null, string? CorrelationId = null);
