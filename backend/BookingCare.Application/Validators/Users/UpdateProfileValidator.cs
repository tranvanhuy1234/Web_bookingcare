using System.Text.RegularExpressions;
using BookingCare.Application.DTOs.Users;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Validators.Users;
public static class UpdateProfileValidator
{
    public static void Validate(UpdateProfileRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Length > 100 || request.FullName.Any(char.IsControl))
            throw new ValidationException("Họ tên bắt buộc, tối đa 100 ký tự.");
        if (request.PhoneNumber is { Length: > 20 } || (!string.IsNullOrWhiteSpace(request.PhoneNumber) && !Regex.IsMatch(request.PhoneNumber, @"^\+?[0-9 ()\-.]{3,20}$")))
            throw new ValidationException("Số điện thoại không hợp lệ.");
    }
}
public static class UserQueryParamsValidator
{
    public static void Validate(UserQuery q)
    {
        if (q.Term?.Length > 200 || q.RoleId <= 0 || q.FromDate > q.ToDate ||
            !new[]{"id","fullname","email","createdat","lastloginat"}.Contains(q.SortBy.ToLowerInvariant()) ||
            !new[]{"ASC","DESC"}.Contains(q.SortDirection.ToUpperInvariant()))
            throw new ValidationException("Bộ lọc hoặc sắp xếp không hợp lệ.");
    }
}

