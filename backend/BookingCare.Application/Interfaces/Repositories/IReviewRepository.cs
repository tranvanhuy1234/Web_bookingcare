using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IReviewRepository : IAddRepository<Review>, IUpdateRepository<Review>
{
    Task<BookingCare.Application.DTOs.Reviews.ReviewAppointmentContext?> GetAppointmentContextAsync(int appointmentId,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.Reviews.ReviewSnapshot?> GetSnapshotAsync(int id,BookingCare.Application.DTOs.Reviews.ReviewScope scope,CancellationToken ct=default);
    Task<PagedResult<BookingCare.Application.DTOs.Reviews.ReviewSnapshot>> SearchReviewsAsync(BookingCare.Application.DTOs.Reviews.ReviewScope scope,ReviewQueryParams query,DateTime? fromUtc,DateTime? toUtc,CancellationToken ct=default);
    Task<PagedResult<BookingCare.Application.DTOs.Reviews.PublicReviewDto>> SearchPublishedAsync(int doctorId,ReviewQueryParams query,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.Reviews.DoctorRatingSummaryDto> GetRatingSummaryAsync(int doctorId,CancellationToken ct=default);
    Task<Review?> GetByIdAsync(int id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<Review?> GetByAppointmentIdAsync(int appointmentId, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default);
    Task<PagedResult<Review>> GetByDoctorIdAsync(int doctorId, PaginationParams pagination, bool includeDeleted = false, CancellationToken cancellationToken = default);
    Task<PagedResult<Review>> GetPublishedReviewsAsync(int doctorId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<double?> GetAverageRatingAsync(int doctorId, CancellationToken cancellationToken = default);
    Task<int> CountByDoctorIdAsync(int doctorId, CancellationToken cancellationToken = default);
}
