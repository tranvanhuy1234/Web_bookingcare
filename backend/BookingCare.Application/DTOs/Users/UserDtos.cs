namespace BookingCare.Application.DTOs.Users;
public record UpdateProfileRequest(string FullName, string? PhoneNumber);
public sealed record UpdateUserRequest(string FullName, string? PhoneNumber) : UpdateProfileRequest(FullName, PhoneNumber);
public record UserProfileDto(int Id, string FullName, string Email, string? PhoneNumber, string? AvatarUrl, bool IsEmailVerified, IReadOnlyList<string> Roles, DateTime CreatedAt, DateTime? UpdatedAt);
public sealed record UserListItemDto(int Id, string FullName, string Email, string? PhoneNumber, string? AvatarUrl, IReadOnlyList<string> Roles, bool IsActive, bool IsEmailVerified, bool IsLocked, bool IsDeleted, DateTime CreatedAt, DateTime? LastLoginAt);
public sealed record UserDetailDto(UserListItemDto Account, int FailedLoginAttempts, DateTime? LockoutEnd, DateTime? UpdatedAt, DateTime? DeletedAt, bool HasDoctorProfile, bool HasPatientProfile);
public sealed record AvatarResponse(string? AvatarUrl);

