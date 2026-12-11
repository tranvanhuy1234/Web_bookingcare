using System.Security.Cryptography;
using System.Text;
using BookingCare.Application.Exceptions;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Reviews;
public static class ReviewVersion
{
    // Deterministic, length-prefixed, nullable-aware representation. Not authentication or SQL rowversion.
    public static string Create(Review r)
    {
        using var bytes=new MemoryStream();
        using(var w=new BinaryWriter(bytes,Encoding.UTF8,true))
        {
            w.Write(r.Id);w.Write(r.AppointmentId);w.Write(r.Rating);Text(w,r.Comment);Text(w,r.DoctorReply);Date(w,r.RepliedAt);
            w.Write((int)r.ModerationStatus);w.Write(r.ModeratedByUserId.HasValue);if(r.ModeratedByUserId.HasValue)w.Write(r.ModeratedByUserId.Value);
            Date(w,r.ModeratedAt);Text(w,r.ModerationReason);w.Write(r.IsDeleted);Date(w,r.DeletedAt);Date(w,r.CreatedAt);Date(w,r.UpdatedAt);
        }
        return Convert.ToHexString(SHA256.HashData(bytes.ToArray()));
    }
    public static void Validate(string? token)
    {if(token is null||token.Length!=64||!token.All(Uri.IsHexDigit))throw new ValidationException("Phiên bản đánh giá không hợp lệ.","INVALID_EXPECTED_VERSION");}
    public static void Expect(Review r,string token)
    {Validate(token);if(!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(Create(r)),Convert.FromHexString(token)))throw new ConflictException("Đánh giá đã thay đổi. Vui lòng tải lại và kiểm tra trước khi gửi.","CONCURRENCY_CONFLICT");}
    private static void Text(BinaryWriter w,string? s){w.Write(s is not null);if(s is not null)w.Write(s);}
    private static void Date(BinaryWriter w,DateTime? d){w.Write(d.HasValue);if(d.HasValue)w.Write(d.Value.Ticks);}
}
