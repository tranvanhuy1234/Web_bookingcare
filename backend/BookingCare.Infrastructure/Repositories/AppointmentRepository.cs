using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class AppointmentRepository(AppDbContext context) : EntityRepository<Appointment, int>(context), IAppointmentRepository
{
    public Task LockAsync(int id, CancellationToken ct = default)
    {
        if (Context.Database.CurrentTransaction is null) throw new InvalidOperationException("Transaction required.");
        var resource = $"BookingCare:Appointment:{id}";
        return Context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource={resource},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
            IF @result<0 THROW 51000,'Appointment lock unavailable',1;
            """, ct);
    }
    public void ExpectVersion(Appointment appointment, byte[] version) => Context.Entry(appointment).Property(a => a.RowVersion).OriginalValue = version;
    public Task<Appointment?> GetWorkflowAsync(int id, bool tracking = false, CancellationToken ct = default) =>
        Query(tracking).Include(a => a.TimeSlot).ThenInclude(t => t.DoctorSchedule).SingleOrDefaultAsync(a => a.Id == id, ct);
    public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default) => Query().AnyAsync(a => a.AppointmentCode == code, ct);
    public Task<bool> IsSlotOccupiedAsync(int slotId, int? excludeId = null, CancellationToken ct = default) =>
        Query().AnyAsync(a => a.TimeSlotId == slotId && (!excludeId.HasValue || a.Id != excludeId) && AppointmentStates.Occupying.Contains(a.Status), ct);
    private static System.Linq.Expressions.Expression<Func<Appointment, BookingCare.Application.DTOs.Appointments.AppointmentSnapshot>> Snapshot(bool includePatient, bool detail) =>
        a => new BookingCare.Application.DTOs.Appointments.AppointmentSnapshot {
            Id=a.Id,AppointmentCode=a.AppointmentCode,PatientId=a.PatientId,DoctorId=a.DoctorId,SpecialtyId=a.SpecialtyId,TimeSlotId=a.TimeSlotId,
            DoctorName=a.Doctor.User.FullName,DoctorAvatarUrl=a.Doctor.User.AvatarUrl,SpecialtyName=a.Specialty.Name,
            PatientName=includePatient?a.Patient.User.FullName:null,PhoneNumber=includePatient&&detail?a.Patient.User.PhoneNumber:null,
            DateOfBirth=includePatient&&detail?a.Patient.DateOfBirth:null,Gender=includePatient&&detail?a.Patient.Gender:null,
            WorkDate=a.TimeSlot.DoctorSchedule.WorkDate,StartTime=a.TimeSlot.StartTime,EndTime=a.TimeSlot.EndTime,Status=a.Status,
            ConsultationFee=a.ConsultationFee,Reason=detail?a.Reason:null,CancellationReason=detail?a.CancellationReason:null,
            CreatedAt=a.CreatedAt,UpdatedAt=a.UpdatedAt,ConfirmedAt=a.ConfirmedAt,CancelledAt=a.CancelledAt,CompletedAt=a.CompletedAt,
            RescheduledFromId=a.RescheduledFromId,RescheduledToId=a.ReplacementAppointment==null?null:a.ReplacementAppointment.Id,RowVersion=a.RowVersion
        };
    public Task<BookingCare.Application.DTOs.Appointments.AppointmentSnapshot?> GetSnapshotAsync(int id, bool includePatient, CancellationToken ct = default) =>
        Query().Where(a => a.Id == id).Select(Snapshot(includePatient,true)).SingleOrDefaultAsync(ct);
    public Task<PagedResult<BookingCare.Application.DTOs.Appointments.AppointmentSnapshot>> SearchManagementAsync(AppointmentQueryParams q, bool includePatient, DateOnly today, TimeOnly now, CancellationToken ct = default)
    {
        var source = Query();
        if(q.PatientId.HasValue) source=source.Where(a=>a.PatientId==q.PatientId);
        if(q.DoctorId.HasValue) source=source.Where(a=>a.DoctorId==q.DoctorId);
        if(q.SpecialtyId.HasValue) source=source.Where(a=>a.SpecialtyId==q.SpecialtyId);
        if(q.Status.HasValue) source=source.Where(a=>a.Status==q.Status);
        if(q.FromDate.HasValue) source=source.Where(a=>a.TimeSlot.DoctorSchedule.WorkDate>=q.FromDate);
        if(q.ToDate.HasValue) source=source.Where(a=>a.TimeSlot.DoctorSchedule.WorkDate<=q.ToDate);
        if(q.MinFee.HasValue) source=source.Where(a=>a.ConsultationFee>=q.MinFee);
        if(q.MaxFee.HasValue) source=source.Where(a=>a.ConsultationFee<=q.MaxFee);
        if(!string.IsNullOrWhiteSpace(q.Keyword)) source=source.Where(a=>a.AppointmentCode.Contains(q.Keyword)||a.Patient.User.FullName.Contains(q.Keyword)||a.Doctor.User.FullName.Contains(q.Keyword));
        if(q.Upcoming) source=source.Where(a=>(a.Status==AppointmentStatus.Pending||a.Status==AppointmentStatus.Confirmed) &&
            (a.TimeSlot.DoctorSchedule.WorkDate>today||a.TimeSlot.DoctorSchedule.WorkDate==today&&a.TimeSlot.StartTime>now));
        if(q.History) source=source.Where(a=>(a.Status!=AppointmentStatus.Pending&&a.Status!=AppointmentStatus.Confirmed)||
            a.TimeSlot.DoctorSchedule.WorkDate<today||a.TimeSlot.DoctorSchedule.WorkDate==today&&a.TimeSlot.StartTime<=now);
        var desc=q.SortDirection=="DESC";
        IOrderedQueryable<Appointment> ordered = q.SortBy switch
        {
            "CreatedAt"=>desc?source.OrderByDescending(a=>a.CreatedAt):source.OrderBy(a=>a.CreatedAt),
            "ConsultationFee"=>desc?source.OrderByDescending(a=>a.ConsultationFee):source.OrderBy(a=>a.ConsultationFee),
            _=>desc?source.OrderByDescending(a=>a.TimeSlot.DoctorSchedule.WorkDate).ThenByDescending(a=>a.TimeSlot.StartTime):
                source.OrderBy(a=>a.TimeSlot.DoctorSchedule.WorkDate).ThenBy(a=>a.TimeSlot.StartTime)
        };
        ordered=desc?ordered.ThenByDescending(a=>a.Id):ordered.ThenBy(a=>a.Id);
        return QueryPaging.PageAsync(ordered,Snapshot(includePatient,false),q.Pagination,ct);
    }

    public Task<Appointment?> GetByCodeAsync(string code, bool tracking = false, CancellationToken cancellationToken = default) =>
        Query(tracking).SingleOrDefaultAsync(x => x.AppointmentCode == code, cancellationToken);

    public Task<PagedResult<Appointment>> GetByPatientIdAsync(int patientId, PaginationParams pagination, CancellationToken cancellationToken = default) =>
        SearchAsync(new AppointmentQuery(pagination, PatientId: patientId), cancellationToken);

    public Task<PagedResult<Appointment>> GetByDoctorIdAsync(int doctorId, PaginationParams pagination, CancellationToken cancellationToken = default) =>
        SearchAsync(new AppointmentQuery(pagination, DoctorId: doctorId), cancellationToken);

    public Task<PagedResult<Appointment>> GetByTimeSlotIdAsync(int timeSlotId, PaginationParams pagination, CancellationToken cancellationToken = default) =>
        QueryPaging.PageAsync(Query().Where(x => x.TimeSlotId == timeSlotId).OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id), pagination, cancellationToken);

    public Task<bool> IsTimeSlotBookedAsync(int timeSlotId, CancellationToken cancellationToken = default) =>
        Query().AnyAsync(x => x.TimeSlotId == timeSlotId && AppointmentStates.Occupying.Contains(x.Status), cancellationToken);

    public Task<bool> HasOverlappingAppointmentAsync(int patientId, DateOnly workDate, TimeOnly start, TimeOnly end, int? excludeAppointmentId = null, CancellationToken cancellationToken = default)
    {
        if (end <= start) throw new ArgumentException("Khoảng giờ phải nằm trong cùng ngày và có thời lượng dương.");
        return Query().AnyAsync(x => x.PatientId == patientId && x.TimeSlot.DoctorSchedule.WorkDate == workDate &&
            AppointmentStates.Occupying.Contains(x.Status) && (!excludeAppointmentId.HasValue || x.Id != excludeAppointmentId) &&
            x.TimeSlot.StartTime < end && start < x.TimeSlot.EndTime, cancellationToken);
    }

    public Task<PagedResult<Appointment>> SearchAsync(AppointmentQuery query, CancellationToken cancellationToken = default)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue) QueryPaging.DateRange(query.FromDate.Value, query.ToDate.Value);
        var appointments = Query();
        if (query.PatientId.HasValue) appointments = appointments.Where(x => x.PatientId == query.PatientId);
        if (query.DoctorId.HasValue) appointments = appointments.Where(x => x.DoctorId == query.DoctorId);
        if (query.SpecialtyId.HasValue) appointments = appointments.Where(x => x.SpecialtyId == query.SpecialtyId);
        if (query.Status.HasValue) appointments = appointments.Where(x => x.Status == query.Status);
        if (query.FromDate.HasValue) appointments = appointments.Where(x => x.TimeSlot.DoctorSchedule.WorkDate >= query.FromDate);
        if (query.ToDate.HasValue) appointments = appointments.Where(x => x.TimeSlot.DoctorSchedule.WorkDate <= query.ToDate);
        var ordered = query.Sort switch
        {
            AppointmentSort.WorkDateAscending => appointments.OrderBy(x => x.TimeSlot.DoctorSchedule.WorkDate).ThenBy(x => x.TimeSlot.StartTime).ThenBy(x => x.Id),
            AppointmentSort.WorkDateDescending => appointments.OrderByDescending(x => x.TimeSlot.DoctorSchedule.WorkDate).ThenByDescending(x => x.TimeSlot.StartTime).ThenByDescending(x => x.Id),
            AppointmentSort.CreatedAtDescending => appointments.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id),
            _ => throw new ArgumentOutOfRangeException(nameof(query))
        };
        return QueryPaging.PageAsync(ordered, query.Pagination, cancellationToken);
    }
}
