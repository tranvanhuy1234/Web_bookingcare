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

public sealed class DoctorRepository(AppDbContext context) : EntityRepository<Doctor, int>(context), IDoctorRepository
{
    public Task LockAsync(int id,CancellationToken ct=default)
    {
        if(Context.Database.CurrentTransaction is null) throw new InvalidOperationException("Transaction required.");
        var resource=$"BookingCare:Doctor:{id}";
        return Context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource={resource},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
            IF @result<0 THROW 51000,'Doctor lock unavailable',1;
            """,ct);
    }
    public Task<Doctor?> GetManagementAsync(int id,bool tracking=false,CancellationToken ct=default)=>
        (tracking?Context.Doctors.AsTracking():Context.Doctors.AsNoTracking()).SingleOrDefaultAsync(d=>d.Id==id,ct);
    public async Task<IReadOnlyList<DoctorSpecialty>> GetLinksAsync(int id,bool tracking=false,CancellationToken ct=default)=>
        await (tracking?Context.DoctorSpecialties.AsTracking():Context.DoctorSpecialties.AsNoTracking()).Where(s=>s.DoctorId==id).OrderBy(s=>s.SpecialtyId).ToListAsync(ct);
    public Task<bool> HasPendingAppointmentsAsync(int id,int? specialtyId=null,CancellationToken ct=default)=>
        Context.Appointments.AnyAsync(a=>a.DoctorId==id && (!specialtyId.HasValue || a.SpecialtyId==specialtyId) &&
            (a.Status==AppointmentStatus.Pending || a.Status==AppointmentStatus.Confirmed),ct);
    public Task<bool> HasFutureSchedulesAsync(int id,DateOnly today,CancellationToken ct=default)=>
        Context.DoctorSchedules.AnyAsync(s=>s.DoctorId==id && s.IsActive && s.WorkDate>=today,ct);
    public Task<bool> IsPublicEligibleAsync(int id, CancellationToken ct = default) => Context.Doctors.AsNoTracking().Where(PublicEligible).AnyAsync(d => d.Id == id, ct);
    internal static readonly System.Linq.Expressions.Expression<Func<Doctor,bool>> PublicEligible =
        d=>d.IsActive && !d.IsDeleted && d.User.IsActive && !d.User.IsDeleted &&
            d.User.UserRoles.Any(r=>r.Role.Name=="Doctor") &&
            d.DoctorSpecialties.Any(s=>s.IsActive && s.IsPrimary && s.Specialty.IsActive && !s.Specialty.IsDeleted);
    private static readonly System.Linq.Expressions.Expression<Func<Doctor,DoctorDto>> PublicProjection =
        d=>new DoctorDto(d.Id,d.User.FullName,d.User.AvatarUrl,d.Qualification,d.ExperienceYears,d.Biography,d.ConsultationFee,
            d.DoctorSpecialties.Where(s=>s.IsActive && s.Specialty.IsActive && !s.Specialty.IsDeleted).OrderByDescending(s=>s.IsPrimary).ThenBy(s=>s.SpecialtyId)
                .Select(s=>new PublicDoctorSpecialtyDto(s.SpecialtyId,s.Specialty.Name,s.Specialty.Slug,s.IsPrimary)).ToList(),
            d.Appointments.Where(a=>a.Status==AppointmentStatus.Completed && a.Review!=null && !a.Review.IsDeleted && a.Review.ModerationStatus==ReviewModerationStatus.Published).Average(a=>(double?)a.Review!.Rating),
            d.Appointments.Count(a=>a.Status==AppointmentStatus.Completed && a.Review!=null && !a.Review.IsDeleted && a.Review.ModerationStatus==ReviewModerationStatus.Published));
    private static readonly System.Linq.Expressions.Expression<Func<Doctor,DoctorProfileDto>> ProfileProjection =
        d=>new DoctorProfileDto { Id=d.Id,UserId=d.UserId,FullName=d.User.FullName,Email=d.User.Email,PhoneNumber=d.User.PhoneNumber,AvatarUrl=d.User.AvatarUrl,
            Qualification=d.Qualification,ExperienceYears=d.ExperienceYears,Biography=d.Biography,ConsultationFee=d.ConsultationFee,
            IsActive=d.IsActive,IsDeleted=d.IsDeleted,UserIsActive=d.User.IsActive,UserIsDeleted=d.User.IsDeleted,
            CreatedAt=d.CreatedAt,UpdatedAt=d.UpdatedAt,DeletedAt=d.DeletedAt,
            Specialties=d.DoctorSpecialties.OrderBy(s=>s.SpecialtyId).Select(s=>new DoctorSpecialtyDto(s.SpecialtyId,s.Specialty.Name,s.Specialty.Slug,
                s.IsPrimary,s.IsActive,s.Specialty.IsActive,s.Specialty.IsDeleted)).ToList() };
    public Task<DoctorProfileDto?> GetProfileAsync(int id,CancellationToken ct=default)=>
        Context.Doctors.AsNoTracking().Where(d=>d.Id==id).Select(ProfileProjection).SingleOrDefaultAsync(ct);
    public Task<DoctorDto?> GetPublicProfileAsync(int id,CancellationToken ct=default)=>
        Context.Doctors.AsNoTracking().Where(PublicEligible).Where(d=>d.Id==id).Select(PublicProjection).SingleOrDefaultAsync(ct);
    private IQueryable<Doctor> Filter(DoctorQuery q,bool publicOnly)
    {
        var source=Context.Doctors.AsNoTracking();
        source=publicOnly?source.Where(PublicEligible):source.Where(d=>d.IsDeleted==q.IsDeleted);
        if(!string.IsNullOrWhiteSpace(q.Name)) source=source.Where(d=>d.User.FullName.Contains(q.Name));
        if(!publicOnly && q.IsActive.HasValue) source=source.Where(d=>d.IsActive==q.IsActive);
        if(q.SpecialtyId.HasValue) source=source.Where(d=>d.DoctorSpecialties.Any(s=>s.SpecialtyId==q.SpecialtyId && s.IsActive && s.Specialty.IsActive && !s.Specialty.IsDeleted));
        if(q.MinFee.HasValue) source=source.Where(d=>d.ConsultationFee>=q.MinFee);
        if(q.MaxFee.HasValue) source=source.Where(d=>d.ConsultationFee<=q.MaxFee);
        if(q.MinExperienceYears.HasValue) source=source.Where(d=>d.ExperienceYears>=q.MinExperienceYears);
        if(q.MaxExperienceYears.HasValue) source=source.Where(d=>d.ExperienceYears<=q.MaxExperienceYears);
        return source;
    }
    private static IOrderedQueryable<Doctor> Order(IQueryable<Doctor> source,DoctorQuery q)
    {
        var desc=q.SortDirection.Equals("DESC",StringComparison.OrdinalIgnoreCase);
        var field=q.SortBy.ToLowerInvariant();
        if(field=="rating")
        {
            var rated=source.OrderByDescending(d=>d.Appointments.Any(a=>a.Status==AppointmentStatus.Completed && a.Review!=null && !a.Review.IsDeleted && a.Review.ModerationStatus==ReviewModerationStatus.Published));
            var average=desc?rated.ThenByDescending(d=>d.Appointments.Where(a=>a.Status==AppointmentStatus.Completed && a.Review!=null && !a.Review.IsDeleted && a.Review.ModerationStatus==ReviewModerationStatus.Published).Average(a=>(double?)a.Review!.Rating)):
                rated.ThenBy(d=>d.Appointments.Where(a=>a.Status==AppointmentStatus.Completed && a.Review!=null && !a.Review.IsDeleted && a.Review.ModerationStatus==ReviewModerationStatus.Published).Average(a=>(double?)a.Review!.Rating));
            return average.ThenByDescending(d=>d.Appointments.Count(a=>a.Status==AppointmentStatus.Completed && a.Review!=null && !a.Review.IsDeleted && a.Review.ModerationStatus==ReviewModerationStatus.Published)).ThenBy(d=>d.Id);
        }
        if(field=="reviewcount")
        {
            var rated=source.OrderByDescending(d=>d.Appointments.Any(a=>a.Status==AppointmentStatus.Completed && a.Review!=null && !a.Review.IsDeleted && a.Review.ModerationStatus==ReviewModerationStatus.Published));
            var count=desc?rated.ThenByDescending(d=>d.Appointments.Count(a=>a.Status==AppointmentStatus.Completed && a.Review!=null && !a.Review.IsDeleted && a.Review.ModerationStatus==ReviewModerationStatus.Published)):
                rated.ThenBy(d=>d.Appointments.Count(a=>a.Status==AppointmentStatus.Completed && a.Review!=null && !a.Review.IsDeleted && a.Review.ModerationStatus==ReviewModerationStatus.Published));
            return count.ThenBy(d=>d.Id);
        }
        var sorted=field switch {
            "fee" or "consultationfee"=>desc?source.OrderByDescending(d=>d.ConsultationFee):source.OrderBy(d=>d.ConsultationFee),
            "experience" or "experienceyears"=>desc?source.OrderByDescending(d=>d.ExperienceYears):source.OrderBy(d=>d.ExperienceYears),
            "createdat"=>desc?source.OrderByDescending(d=>d.CreatedAt):source.OrderBy(d=>d.CreatedAt),
            _=>desc?source.OrderByDescending(d=>d.User.FullName):source.OrderBy(d=>d.User.FullName)
        };
        return desc?sorted.ThenByDescending(d=>d.Id):sorted.ThenBy(d=>d.Id);
    }
    public Task<PagedResult<DoctorDto>> SearchPublicAsync(DoctorQuery q,CancellationToken ct=default)=>
        QueryPaging.PageAsync(Order(Filter(q,true),q),PublicProjection,q.Pagination,ct);
    public Task<PagedResult<DoctorProfileDto>> SearchManagementAsync(DoctorQuery q,CancellationToken ct=default)=>
        QueryPaging.PageAsync(Order(Filter(q,false),q),ProfileProjection,q.Pagination,ct);

    protected override IQueryable<Doctor> Source => Context.Doctors.Where(x => !x.IsDeleted && !x.User.IsDeleted);
    private static readonly System.Linq.Expressions.Expression<Func<Doctor, DoctorSummary>> SummaryProjection =
        x => new DoctorSummary(x.Id, x.UserId, x.User.FullName, x.ConsultationFee, x.ExperienceYears, x.IsActive && x.User.IsActive,
            x.DoctorSpecialties.Where(s => s.IsActive && s.Specialty.IsActive && !s.Specialty.IsDeleted)
                .OrderBy(s => s.Specialty.Name).ThenBy(s => s.SpecialtyId)
                .Select(s => new SpecialtySummary(s.SpecialtyId, s.Specialty.Name, s.Specialty.Slug)).ToList());

    public Task<Doctor?> GetByUserIdAsync(int userId, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default) =>
        (tracking ? Context.Doctors.AsTracking() : Context.Doctors.AsNoTracking()).SingleOrDefaultAsync(
            x => x.UserId == userId && (includeDeleted || (!x.IsDeleted && !x.User.IsDeleted)), cancellationToken);

    public Task<DoctorSummary?> GetWithSpecialtiesAsync(int id, bool includeDeleted = false, CancellationToken cancellationToken = default) =>
        Context.Doctors.AsNoTracking().Where(x => x.Id == id && (includeDeleted || (!x.IsDeleted && !x.User.IsDeleted)))
            .Select(SummaryProjection)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<PagedResult<DoctorSummary>> GetBySpecialtyIdAsync(int specialtyId, PaginationParams pagination, CancellationToken cancellationToken = default) =>
        SearchAsync(new DoctorQuery(pagination, SpecialtyId: specialtyId), cancellationToken);

    public Task<PagedResult<DoctorSummary>> SearchAsync(DoctorQuery query, CancellationToken cancellationToken = default)
    {
        if (query.MinFee < 0 || query.MaxFee < 0 || query.MinExperienceYears < 0 ||
            (query.MinFee.HasValue && query.MaxFee.HasValue && query.MinFee > query.MaxFee))
            throw new ArgumentException("Giới hạn tìm kiếm không hợp lệ.", nameof(query));
        var doctors = Context.Doctors.AsNoTracking().Where(x => query.IncludeDeleted || (!x.IsDeleted && !x.User.IsDeleted));
        if (query.Name is not null) doctors = doctors.Where(x => x.User.FullName.Contains(query.Name));
        if (query.IsActive.HasValue) doctors = doctors.Where(x => (x.IsActive && x.User.IsActive) == query.IsActive.Value);
        if (query.SpecialtyId.HasValue)
            doctors = doctors.Where(x => x.DoctorSpecialties.Any(s => s.SpecialtyId == query.SpecialtyId && s.IsActive && s.Specialty.IsActive && !s.Specialty.IsDeleted));
        if (query.MinFee.HasValue) doctors = doctors.Where(x => x.ConsultationFee >= query.MinFee);
        if (query.MaxFee.HasValue) doctors = doctors.Where(x => x.ConsultationFee <= query.MaxFee);
        if (query.MinExperienceYears.HasValue) doctors = doctors.Where(x => x.ExperienceYears >= query.MinExperienceYears);
        var ordered = query.Sort switch
        {
            DoctorSort.Name => doctors.OrderBy(x => x.User.FullName).ThenBy(x => x.Id),
            DoctorSort.FeeAscending => doctors.OrderBy(x => x.ConsultationFee).ThenBy(x => x.Id),
            DoctorSort.FeeDescending => doctors.OrderByDescending(x => x.ConsultationFee).ThenBy(x => x.Id),
            DoctorSort.ExperienceDescending => doctors.OrderByDescending(x => x.ExperienceYears).ThenBy(x => x.Id),
            _ => throw new ArgumentOutOfRangeException(nameof(query))
        };
        return QueryPaging.PageAsync(ordered, SummaryProjection, query.Pagination, cancellationToken);
    }

    public async Task AddSpecialtyAsync(DoctorSpecialty doctorSpecialty, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Context.DoctorSpecialties.AddAsync(doctorSpecialty, cancellationToken);
    }
}
