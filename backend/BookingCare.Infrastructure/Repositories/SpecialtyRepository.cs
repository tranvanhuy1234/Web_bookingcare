using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;
using BookingCare.Application.DTOs.Specialties;
using Microsoft.Data.SqlClient;

namespace BookingCare.Infrastructure.Repositories;

public sealed class SpecialtyRepository(AppDbContext context) : EntityRepository<Specialty, int>(context), ISpecialtyRepository
{
    public string? UniqueConflictCode(Exception error)
    {
        if (error is not DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } sql }) return null;
        if (sql.Message.Contains("IX_Specialties_Name", StringComparison.Ordinal)) return "SPECIALTY_NAME_ALREADY_EXISTS";
        if (sql.Message.Contains("IX_Specialties_Slug", StringComparison.Ordinal)) return "SPECIALTY_SLUG_ALREADY_EXISTS";
        return null;
    }
    private Task LockResourceAsync(string resource, CancellationToken ct)
    {
        if (Context.Database.CurrentTransaction is null) throw new InvalidOperationException("Transaction required.");
        return Context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
            IF @result < 0 THROW 51000, 'Specialty lock unavailable', 1;
            """, ct);
    }
    public Task LockCatalogAsync(CancellationToken ct = default) => LockResourceAsync("BookingCare:Specialties:Catalog",ct);
    public Task LockAsync(int id,CancellationToken ct = default) => LockResourceAsync($"BookingCare:Specialty:{id}",ct);
    public Task<Specialty?> GetForManagementAsync(int id,bool tracking = false,CancellationToken ct = default) =>
        (tracking ? Context.Specialties.AsTracking() : Context.Specialties.AsNoTracking()).SingleOrDefaultAsync(s=>s.Id==id,ct);
    private static System.Linq.Expressions.Expression<Func<Specialty,int>> ActiveCount =>
        s=>s.DoctorSpecialties.Where(d=>d.IsActive && d.Doctor.IsActive && !d.Doctor.IsDeleted &&
            d.Doctor.User.IsActive && !d.Doctor.User.IsDeleted && d.Doctor.User.UserRoles.Any(r=>r.Role.Name=="Doctor"))
            .Select(d=>d.DoctorId).Distinct().Count();
    // Counts share the same predicate and are correlated SQL aggregates, never per-row client queries.
    private IQueryable<AdminSpecialtyDetailDto> Details() => Context.Specialties.AsNoTracking().Select(s=>
        new AdminSpecialtyDetailDto {
            Id=s.Id, Name=s.Name, Slug=s.Slug, Description=s.Description, ImageUrl=s.ImageUrl,
            DoctorCount=s.DoctorSpecialties.Select(d=>d.DoctorId).Distinct().Count(),
            ActiveDoctorCount=s.DoctorSpecialties.Where(d=>d.IsActive && d.Doctor.IsActive && !d.Doctor.IsDeleted &&
                d.Doctor.User.IsActive && !d.Doctor.User.IsDeleted && d.Doctor.User.UserRoles.Any(r=>r.Role.Name=="Doctor"))
                .Select(d=>d.DoctorId).Distinct().Count(),
            IsActive=s.IsActive, IsDeleted=s.IsDeleted, CreatedAt=s.CreatedAt, UpdatedAt=s.UpdatedAt, DeletedAt=s.DeletedAt
        });
    public Task<bool> HasActiveDoctorsAsync(int id,CancellationToken ct = default) =>
        Context.Specialties.Where(s=>s.Id==id).Select(ActiveCount).AnyAsync(count=>count>0,ct);
    public Task<bool> HasPendingAppointmentsAsync(int id,CancellationToken ct = default) =>
        Context.Appointments.AnyAsync(a=>a.SpecialtyId==id && (a.Status==AppointmentStatus.Pending || a.Status==AppointmentStatus.Confirmed),ct);
    public Task<bool> ImageReferencedAsync(string url,CancellationToken ct = default) =>
        Context.Specialties.AnyAsync(s=>s.ImageUrl==url,ct);
    private IQueryable<AdminSpecialtyDetailDto> Filter(SpecialtyQueryParams q,bool admin)
    {
        var query=Details().Where(s=>admin ? s.IsDeleted==q.IsDeleted : s.IsActive && !s.IsDeleted);
        if (!string.IsNullOrWhiteSpace(q.Keyword)) {
            var keyword=q.Keyword.Trim();
            query=query.Where(s=>s.Name.Contains(keyword) || s.Slug.Contains(keyword));
        }
        if (admin && q.IsActive.HasValue) query=query.Where(s=>s.IsActive==q.IsActive);
        return query;
    }
    private static IOrderedQueryable<AdminSpecialtyDetailDto> Sort(IQueryable<AdminSpecialtyDetailDto> source,SpecialtyQueryParams q,bool admin)
    {
        var field=(q.SortBy ?? (admin ? "CreatedAt" : "Name")).ToLowerInvariant();
        var desc=q.SortDirection.Equals("DESC",StringComparison.OrdinalIgnoreCase) || admin && q.SortBy==null;
        var sorted=field switch {
            "doctorcount" when admin => desc ? source.OrderByDescending(s=>s.DoctorCount) : source.OrderBy(s=>s.DoctorCount),
            "doctorcount" => desc ? source.OrderByDescending(s=>s.ActiveDoctorCount) : source.OrderBy(s=>s.ActiveDoctorCount),
            "createdat" => desc ? source.OrderByDescending(s=>s.CreatedAt) : source.OrderBy(s=>s.CreatedAt),
            _ => desc ? source.OrderByDescending(s=>s.Name) : source.OrderBy(s=>s.Name)
        };
        return desc ? sorted.ThenByDescending(s=>s.Id) : sorted.ThenBy(s=>s.Id);
    }
    public async Task<PagedResult<SpecialtyDto>> SearchPublicAsync(SpecialtyQueryParams q,CancellationToken ct=default)
    {
        var source=Filter(q,false);var count=await source.CountAsync(ct);
        var items=await Sort(source,q,false).Skip((q.PageNumber-1)*q.PageSize).Take(q.PageSize)
            .Select(s=>new SpecialtyDto(s.Id,s.Name,s.Slug,s.ImageUrl,s.ActiveDoctorCount)).ToListAsync(ct);
        return new(items,new PaginationParams(q.PageNumber,q.PageSize),count);
    }
    public async Task<PagedResult<AdminSpecialtyDto>> SearchAdminAsync(SpecialtyQueryParams q,CancellationToken ct=default)
    {
        var source=Filter(q,true);var count=await source.CountAsync(ct);
        var items=await Sort(source,q,true).Skip((q.PageNumber-1)*q.PageSize).Take(q.PageSize)
            .Select(s=>new AdminSpecialtyDto(s.Id,s.Name,s.Slug,s.ImageUrl,s.DoctorCount,s.ActiveDoctorCount,s.IsActive,s.IsDeleted,s.CreatedAt)).ToListAsync(ct);
        return new(items,new PaginationParams(q.PageNumber,q.PageSize),count);
    }
    public Task<AdminSpecialtyDetailDto?> GetAdminDetailAsync(int id,CancellationToken ct=default) =>
        Details().SingleOrDefaultAsync(s=>s.Id==id,ct);
    public Task<SpecialtyDetailDto?> GetPublicDetailAsync(string slug,CancellationToken ct=default) =>
        Details().Where(s=>s.Slug==slug && s.IsActive && !s.IsDeleted)
            .Select(s=>new SpecialtyDetailDto(s.Id,s.Name,s.Slug,s.Description,s.ImageUrl,s.ActiveDoctorCount)).SingleOrDefaultAsync(ct);

    protected override IQueryable<Specialty> Source => Context.Specialties.Where(x => !x.IsDeleted);
    public Task<Specialty?> GetBySlugAsync(string slug, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default) =>
        (tracking ? Context.Specialties.AsTracking() : Context.Specialties.AsNoTracking())
            .SingleOrDefaultAsync(x => x.Slug == slug && (includeDeleted || !x.IsDeleted), cancellationToken);

    public async Task<IReadOnlyList<SpecialtySummary>> GetActiveAsync(int limit = 100, CancellationToken cancellationToken = default) =>
        await Query().Where(x => x.IsActive).OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new SpecialtySummary(x.Id, x.Name, x.Slug)).Take(QueryPaging.Limit(limit)).ToListAsync(cancellationToken);

    // Unique index vẫn giữ giá trị đã xóa mềm, không lọc IsDeleted ở phép kiểm tra trùng.
    public Task<bool> NameExistsAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Context.Specialties.AnyAsync(x => x.Name == name && (!excludeId.HasValue || x.Id != excludeId.Value), cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Context.Specialties.AnyAsync(x => x.Slug == slug && (!excludeId.HasValue || x.Id != excludeId.Value), cancellationToken);
}
