using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;
using BookingCare.Application.DTOs.Profiles;

namespace BookingCare.Infrastructure.Repositories;

public sealed class PatientRepository(AppDbContext context) : EntityRepository<Patient, int>(context), IPatientRepository
{
    public Task<BookingCare.Application.DTOs.Appointments.BookingPatient?> GetBookingProfileAsync(int id, CancellationToken ct = default) =>
        Context.Patients.AsNoTracking().Where(p => p.Id == id).Select(p => new BookingCare.Application.DTOs.Appointments.BookingPatient(
            p.Id, p.UserId, p.User.FullName, p.User.PhoneNumber, p.DateOfBirth, p.Gender, p.IsActive, p.User.IsActive, p.User.IsDeleted,
            p.User.UserRoles.Any(r => r.Role.Name == "Patient"))).SingleOrDefaultAsync(ct);
    public Task LockAsync(int id,CancellationToken ct=default)
    {
        if(Context.Database.CurrentTransaction is null) throw new InvalidOperationException("Transaction required.");
        var resource=$"BookingCare:Patient:{id}";
        return Context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource={resource},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
            IF @result<0 THROW 51000,'Patient lock unavailable',1;
            """,ct);
    }
    public Task<Patient?> GetManagementAsync(int id,bool tracking=false,CancellationToken ct=default)=>
        (tracking?Context.Patients.AsTracking():Context.Patients.AsNoTracking()).SingleOrDefaultAsync(p=>p.Id==id,ct);
    public Task<bool> HasPendingAppointmentsAsync(int id,CancellationToken ct=default)=>
        Context.Appointments.AnyAsync(a=>a.PatientId==id && (a.Status==AppointmentStatus.Pending || a.Status==AppointmentStatus.Confirmed),ct);
    private static readonly System.Linq.Expressions.Expression<Func<Patient,PatientProfileDto>> ProfileProjection =
        p=>new PatientProfileDto { Id=p.Id,UserId=p.UserId,FullName=p.User.FullName,Email=p.User.Email,PhoneNumber=p.User.PhoneNumber,AvatarUrl=p.User.AvatarUrl,
            DateOfBirth=p.DateOfBirth,Gender=p.Gender,Address=p.Address,IsActive=p.IsActive,UserIsActive=p.User.IsActive,UserIsDeleted=p.User.IsDeleted,CreatedAt=p.CreatedAt,UpdatedAt=p.UpdatedAt };
    public Task<PatientProfileDto?> GetProfileAsync(int id,CancellationToken ct=default)=>
        Context.Patients.AsNoTracking().Where(p=>p.Id==id).Select(ProfileProjection).SingleOrDefaultAsync(ct);
    public Task<PagedResult<PatientProfileDto>> SearchManagementAsync(PatientQuery q,CancellationToken ct=default)
    {
        var source=Context.Patients.AsNoTracking();
        if(!string.IsNullOrWhiteSpace(q.Term)) source=source.Where(p=>p.User.FullName.Contains(q.Term) || p.User.Email.Contains(q.Term) || p.User.PhoneNumber!=null && p.User.PhoneNumber.Contains(q.Term));
        if(q.IsActive.HasValue) source=source.Where(p=>p.IsActive==q.IsActive);
        if(q.Gender.HasValue) source=source.Where(p=>p.Gender==q.Gender);
        var today=DateOnly.FromDateTime(DateTime.UtcNow);
        if(q.MinAge.HasValue) { var latest=today.AddYears(-q.MinAge.Value);source=source.Where(p=>p.DateOfBirth!=null && p.DateOfBirth<=latest); }
        if(q.MaxAge.HasValue) { var earliest=today.AddYears(-q.MaxAge.Value-1);source=source.Where(p=>p.DateOfBirth!=null && p.DateOfBirth>earliest); }
        var desc=q.SortDirection.Equals("DESC",StringComparison.OrdinalIgnoreCase);
        var sorted=q.SortBy.ToLowerInvariant() switch {
            "dateofbirth"=>desc?source.OrderByDescending(p=>p.DateOfBirth):source.OrderBy(p=>p.DateOfBirth),
            "createdat"=>desc?source.OrderByDescending(p=>p.CreatedAt):source.OrderBy(p=>p.CreatedAt),
            _=>desc?source.OrderByDescending(p=>p.User.FullName):source.OrderBy(p=>p.User.FullName)
        };
        return QueryPaging.PageAsync(desc?sorted.ThenByDescending(p=>p.Id):sorted.ThenBy(p=>p.Id),ProfileProjection,q.Pagination,ct);
    }

    protected override IQueryable<Patient> Source => Context.Patients.Where(x => !x.User.IsDeleted);
    public Task<Patient?> GetByUserIdAsync(int userId, bool includeDeletedUser = false, bool tracking = false, CancellationToken cancellationToken = default) =>
        (tracking ? Context.Patients.AsTracking() : Context.Patients.AsNoTracking())
            .SingleOrDefaultAsync(x => x.UserId == userId && (includeDeletedUser || !x.User.IsDeleted), cancellationToken);

    public Task<PatientSummary?> GetWithUserAsync(int id, bool includeDeletedUser = false, CancellationToken cancellationToken = default) =>
        Context.Patients.AsNoTracking().Where(x => x.Id == id && (includeDeletedUser || !x.User.IsDeleted))
            .Select(x => new PatientSummary(x.Id, x.UserId, x.User.FullName, x.User.Email, x.IsActive)).SingleOrDefaultAsync(cancellationToken);

    public Task<PagedResult<PatientSummary>> SearchAsync(PatientQuery query, CancellationToken cancellationToken = default)
    {
        var patients = Context.Patients.AsNoTracking().Where(x => query.IncludeDeletedUsers || !x.User.IsDeleted);
        if (query.Term is not null) patients = patients.Where(x => x.User.FullName.Contains(query.Term) || x.User.Email.Contains(query.Term));
        if (query.IsActive.HasValue) patients = patients.Where(x => x.IsActive == query.IsActive.Value);
        return QueryPaging.PageAsync(patients.OrderBy(x => x.User.FullName).ThenBy(x => x.Id),
            x => new PatientSummary(x.Id, x.UserId, x.User.FullName, x.User.Email, x.IsActive), query.Pagination, cancellationToken);
    }
}
