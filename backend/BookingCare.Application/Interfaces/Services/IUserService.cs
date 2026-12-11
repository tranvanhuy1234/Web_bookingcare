using BookingCare.Application.DTOs.Users;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Models.Storage;
namespace BookingCare.Application.Interfaces.Services;
public interface IUserService
{
    Task<UserProfileDto> GetCurrentProfileAsync(CancellationToken ct = default);
    Task<UserProfileDto> UpdateCurrentProfileAsync(UpdateProfileRequest request, CancellationToken ct = default);
    Task<AvatarResponse> UpdateAvatarAsync(FileUploadRequest request, CancellationToken ct = default);
    Task RemoveAvatarAsync(CancellationToken ct = default);
    Task<PagedResult<UserListItemDto>> GetUsersAsync(UserQuery query, CancellationToken ct = default);
    Task<UserDetailDto> GetUserByIdAsync(int id, CancellationToken ct = default);
    Task UpdateUserAsync(int id, UpdateUserRequest request, CancellationToken ct = default);
    Task ActivateUserAsync(int id, CancellationToken ct = default);
    Task DeactivateUserAsync(int id, CancellationToken ct = default);
    Task UnlockUserAsync(int id, CancellationToken ct = default);
    Task SoftDeleteUserAsync(int id, CancellationToken ct = default);
    Task RestoreUserAsync(int id, CancellationToken ct = default);
}

