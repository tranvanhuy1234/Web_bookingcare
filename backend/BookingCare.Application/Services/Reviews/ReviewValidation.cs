using BookingCare.Application.Exceptions;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Services.Reviews;
public static class ReviewValidation
{
    public static void Id(int id){if(id<=0)throw new ValidationException("Mã tài nguyên phải là số nguyên dương.","INVALID_REVIEW_ID");}
    public static string? Content(int rating,string? comment)
    {
        if(rating is <1 or >5)throw new ValidationException("Vui lòng chọn từ 1 đến 5 sao.","INVALID_RATING");
        if(comment?.Length>2000)throw new ValidationException("Nhận xét tối đa 2000 ký tự.","COMMENT_TOO_LONG");
        return string.IsNullOrWhiteSpace(comment)?null:comment.Trim();
    }
    public static string Reply(string? value)=>Required(value,2000,"REPLY_REQUIRED");
    public static string Reason(string? value)=>Required(value,500,"MODERATION_REASON_REQUIRED");
    private static string Required(string? value,int max,string code)
    {
        if(string.IsNullOrWhiteSpace(value))throw new ValidationException("Vui lòng nhập nội dung bắt buộc.",code);
        if(value.Length>max)throw new ValidationException($"Nội dung tối đa {max} ký tự.","REVIEW_TEXT_TOO_LONG");
        return value.Trim();
    }
    public static void Query(ReviewQueryParams q,bool admin=false)
    {
        if(q.Rating is <1 or >5 || q.ModerationStatus.HasValue&&!Enum.IsDefined(q.ModerationStatus.Value) ||
            q.DoctorId<=0||q.PatientId<=0||q.Keyword?.Length>200||q.FromDate>q.ToDate||q.FromDate==DateOnly.MinValue||q.ToDate==DateOnly.MaxValue||
            !new[]{"createdat","rating","updatedat","moderatedat"}.Contains(q.SortBy.ToLowerInvariant())||
            !new[]{"ASC","DESC"}.Contains(q.SortDirection.ToUpperInvariant()))
            throw new ValidationException("Bộ lọc đánh giá không hợp lệ.","INVALID_REVIEW_QUERY");
        if(!admin&&(q.IsDeleted||q.DoctorId.HasValue||q.PatientId.HasValue||!string.IsNullOrWhiteSpace(q.Keyword)))
            throw new ValidationException("Bộ lọc ngoài phạm vi tài khoản.","INVALID_REVIEW_QUERY");
    }
}
