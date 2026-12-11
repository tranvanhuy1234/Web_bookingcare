namespace BookingCare.Application.Models.Queries;

// Read model phục vụ repository; không là API DTO, không chứa hash mật khẩu/token.
public sealed record UserSummary(int Id, string FullName, string Email, bool IsActive, bool IsDeleted);
public sealed record SpecialtySummary(int Id, string Name, string Slug);
public sealed record DoctorSummary(int Id, int UserId, string FullName, decimal ConsultationFee,
    int ExperienceYears, bool IsActive, IReadOnlyList<SpecialtySummary> Specialties);
public sealed record PatientSummary(int Id, int UserId, string FullName, string Email, bool IsActive);
public sealed record ConversationMemberSummary(int UserId, string FullName, DateTime JoinedAt,
    DateTime? LeftAt, long? LastReadMessageId, bool IsMuted, bool IsArchived);
