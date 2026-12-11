using BookingCare.Application.DTOs.Specialties;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Common.Pagination;
namespace BookingCare.Application.Validators.Specialties;
public static class SpecialtyValidator
{
    public static void Validate(CreateSpecialtyRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 100 || request.Name.Any(char.IsControl))
            throw new ValidationException("Tên chuyên khoa bắt buộc và tối đa 100 ký tự.");
        if (request.Description?.Length > 2000)
            throw new ValidationException("Mô tả tối đa 2000 ký tự.");
    }
    public static void Validate(SpecialtyQueryParams query, bool admin)
    {
        var sorts = admin ? new[]{"name","createdat","doctorcount"} : new[]{"name","doctorcount"};
        if (query.Keyword?.Length > 100 || !sorts.Contains((query.SortBy ?? (admin ? "CreatedAt" : "Name")).ToLowerInvariant()) ||
            !new[]{"ASC","DESC"}.Contains(query.SortDirection.ToUpperInvariant()) ||
            query.PageNumber < 1 || query.PageSize is < 1 or > 100 || (long)(query.PageNumber-1)*query.PageSize>int.MaxValue)
            throw new ValidationException("Bộ lọc, sắp xếp hoặc phân trang không hợp lệ.");
    }
    public static PaginationParams Page(SpecialtyQueryParams q) => new(q.PageNumber,q.PageSize);
}

