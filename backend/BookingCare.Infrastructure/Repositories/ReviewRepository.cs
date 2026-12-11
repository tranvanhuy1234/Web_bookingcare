using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.DTOs.Reviews;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class ReviewRepository(AppDbContext context) : EntityRepository<Review, int>(context), IReviewRepository
{
    private static readonly System.Linq.Expressions.Expression<Func<Appointment,ReviewAppointmentContext>> AppointmentContext =
        a=>new(a.Id,a.Status,a.PatientId,a.Patient.UserId,a.Patient.IsActive,a.Patient.User.FullName,a.DoctorId,a.Doctor.UserId,a.Doctor.User.FullName,
            a.Doctor.User.AvatarUrl,a.AppointmentCode,a.Specialty.Name,a.Doctor.IsActive&&!a.Doctor.IsDeleted);
    private static readonly System.Linq.Expressions.Expression<Func<Review,ReviewSnapshot>> Snapshot =
        r=>new(r,new(r.AppointmentId,r.Appointment.Status,r.Appointment.PatientId,r.Appointment.Patient.UserId,r.Appointment.Patient.IsActive,r.Appointment.Patient.User.FullName,
            r.Appointment.DoctorId,r.Appointment.Doctor.UserId,r.Appointment.Doctor.User.FullName,r.Appointment.Doctor.User.AvatarUrl,r.Appointment.AppointmentCode,r.Appointment.Specialty.Name,r.Appointment.Doctor.IsActive&&!r.Appointment.Doctor.IsDeleted));
    private static readonly System.Linq.Expressions.Expression<Func<Review,PublicReviewDto>> PublicProjection =
        r=>new(r.Id,r.Rating,r.Comment,"Bệnh nhân ẩn danh",r.DoctorReply,r.RepliedAt,r.CreatedAt,r.Appointment.Status==AppointmentStatus.Completed);
    public Task<ReviewAppointmentContext?> GetAppointmentContextAsync(int appointmentId,CancellationToken ct=default) =>
        Context.Appointments.AsNoTracking().Where(a=>a.Id==appointmentId).Select(AppointmentContext).SingleOrDefaultAsync(ct);
    // No global EF query filters exist. Scope deliberately retains historical related accounts/profiles.
    private IQueryable<Review> Scoped(ReviewScope scope,bool detail=false)
    {
        var q=Context.Reviews.AsNoTracking();
        return scope.Audience switch {
            ReviewAudience.Patient=>q.Where(r=>r.Appointment.PatientId==scope.ProfileId&&(detail||!r.IsDeleted)),
            ReviewAudience.Doctor=>q.Where(r=>r.Appointment.DoctorId==scope.ProfileId&&!r.IsDeleted&&r.ModerationStatus==ReviewModerationStatus.Published&&r.Appointment.Status==AppointmentStatus.Completed),
            ReviewAudience.Admin=>q,
            _=>throw new ArgumentOutOfRangeException(nameof(scope))
        };
    }
    public Task<ReviewSnapshot?> GetSnapshotAsync(int id,ReviewScope scope,CancellationToken ct=default)=>
        Scoped(scope,true).Where(r=>r.Id==id).Select(Snapshot).SingleOrDefaultAsync(ct);
    private static IOrderedQueryable<Review> Order(IQueryable<Review> source,ReviewQueryParams q)
    {
        var desc=q.SortDirection.Equals("DESC",StringComparison.OrdinalIgnoreCase);
        var result=q.SortBy.ToLowerInvariant() switch {
            "rating"=>desc?source.OrderByDescending(r=>r.Rating):source.OrderBy(r=>r.Rating),
            "updatedat"=>desc?source.OrderByDescending(r=>r.UpdatedAt??r.CreatedAt):source.OrderBy(r=>r.UpdatedAt??r.CreatedAt),
            "moderatedat"=>desc?source.OrderByDescending(r=>r.ModeratedAt):source.OrderBy(r=>r.ModeratedAt),
            _=>desc?source.OrderByDescending(r=>r.CreatedAt):source.OrderBy(r=>r.CreatedAt)
        };
        return desc?result.ThenByDescending(r=>r.Id):result.ThenBy(r=>r.Id);
    }
    public Task<PagedResult<ReviewSnapshot>> SearchReviewsAsync(ReviewScope scope,ReviewQueryParams q,DateTime? fromUtc,DateTime? toUtc,CancellationToken ct=default)
    {
        var source=Scoped(scope);
        if(scope.Audience==ReviewAudience.Admin)source=source.Where(r=>r.IsDeleted==q.IsDeleted);
        if(q.ModerationStatus.HasValue&&scope.Audience!=ReviewAudience.Doctor)source=source.Where(r=>r.ModerationStatus==q.ModerationStatus);
        if(q.Rating.HasValue)source=source.Where(r=>r.Rating==q.Rating);
        if(q.HasReply.HasValue)source=source.Where(r=>(r.DoctorReply!=null)==q.HasReply);
        if(fromUtc.HasValue)source=source.Where(r=>r.CreatedAt>=fromUtc);
        if(toUtc.HasValue)source=source.Where(r=>r.CreatedAt<toUtc);
        if(scope.Audience==ReviewAudience.Admin)
        {
            if(q.DoctorId.HasValue)source=source.Where(r=>r.Appointment.DoctorId==q.DoctorId);
            if(q.PatientId.HasValue)source=source.Where(r=>r.Appointment.PatientId==q.PatientId);
            if(!string.IsNullOrWhiteSpace(q.Keyword))
            {
                var term=q.Keyword.Trim();int.TryParse(term,out var id);
                source=source.Where(r=>r.Appointment.Patient.User.FullName.Contains(term)||r.Appointment.Doctor.User.FullName.Contains(term)||r.Appointment.AppointmentCode.Contains(term)||r.Id==id);
            }
        }
        return QueryPaging.PageAsync(Order(source,q),Snapshot,q.Pagination,ct);
    }
    public Task<PagedResult<PublicReviewDto>> SearchPublishedAsync(int doctorId,ReviewQueryParams q,CancellationToken ct=default)
    {
        var source=Published(doctorId);if(q.Rating.HasValue)source=source.Where(r=>r.Rating==q.Rating);
        return QueryPaging.PageAsync(Order(source,q),PublicProjection,q.Pagination,ct);
    }
    private IQueryable<DoctorRatingSummaryDto> SummaryQuery(int doctorId)=>Published(doctorId).GroupBy(r=>r.Appointment.DoctorId)
        .Select(g=>new DoctorRatingSummaryDto(g.Key,g.Average(r=>(double?)r.Rating),g.Count(),g.Count(r=>r.Rating==5),g.Count(r=>r.Rating==4),g.Count(r=>r.Rating==3),g.Count(r=>r.Rating==2),g.Count(r=>r.Rating==1)));
    public async Task<DoctorRatingSummaryDto> GetRatingSummaryAsync(int doctorId,CancellationToken ct=default)=>
        await SummaryQuery(doctorId).SingleOrDefaultAsync(ct)??DoctorRatingSummaryDto.Empty(doctorId);

    protected override IQueryable<Review> Source => Context.Reviews.Where(x => !x.IsDeleted);
    private IQueryable<Review> Published(int doctorId) =>
        Query().Where(x => x.Appointment.DoctorId == doctorId && x.ModerationStatus == ReviewModerationStatus.Published && x.Appointment.Status==AppointmentStatus.Completed);

    public Task<Review?> GetByAppointmentIdAsync(int appointmentId, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default) =>
        (tracking ? Context.Reviews.AsTracking() : Context.Reviews.AsNoTracking())
            .SingleOrDefaultAsync(x => x.AppointmentId == appointmentId && (includeDeleted || !x.IsDeleted), cancellationToken);

    public Task<PagedResult<Review>> GetByDoctorIdAsync(int doctorId, PaginationParams pagination, bool includeDeleted = false, CancellationToken cancellationToken = default) =>
        QueryPaging.PageAsync(Context.Reviews.AsNoTracking().Where(x => x.Appointment.DoctorId == doctorId && (includeDeleted || !x.IsDeleted))
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id), pagination, cancellationToken);

    public Task<PagedResult<Review>> GetPublishedReviewsAsync(int doctorId, PaginationParams pagination, CancellationToken cancellationToken = default) =>
        QueryPaging.PageAsync(Published(doctorId).OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id), pagination, cancellationToken);

    // Average trả null khi chưa có review Published; không tải review vào bộ nhớ.
    public Task<double?> GetAverageRatingAsync(int doctorId, CancellationToken cancellationToken = default) =>
        Published(doctorId).Select(x => (double?)x.Rating).AverageAsync(cancellationToken);

    public Task<int> CountByDoctorIdAsync(int doctorId, CancellationToken cancellationToken = default) =>
        Published(doctorId).CountAsync(cancellationToken);
}
