using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Services;
namespace BookingCare.Application.Services.Reviews;
public sealed class ReviewReplyService(ReviewAccess access):IReviewReplyService
{
    private async Task<DoctorReviewDto> WriteAsync(int id,string version,string? reply,string action,CancellationToken ct)
    {
        var value=action=="delete"?null:ReviewValidation.Reply(reply);
        await access.ChangeAsync(ReviewAudience.Doctor,id,version,(r,a)=>{
            ReviewAccess.Available(r);ReviewAccess.Completed(a);
            if(r.ModerationStatus!=Domain.Enums.ReviewModerationStatus.Published)throw new ConflictException("Chỉ phản hồi đánh giá đã công bố.","REVIEW_NOT_PUBLISHED");
            if(action=="create"&&r.DoctorReply is not null)throw new ConflictException("Đánh giá đã có phản hồi.","REPLY_ALREADY_EXISTS");
            if(action!="create"&&r.DoctorReply is null)throw new NotFoundException("Không tìm thấy phản hồi.","REPLY_NOT_FOUND");
            if(r.DoctorReply==value)return Task.FromResult(new ReviewChange(r,false));
            r.DoctorReply=value;r.RepliedAt=value is null?null:access.Now;access.Touch(r);
            return Task.FromResult(new ReviewChange(r,true,action=="create"?ReviewNoticeKind.ReplyCreated:null));
        },ct);
        return ReviewMappings.Doctor(await access.ReadAsync(ReviewAudience.Doctor,id,ct));
    }
    public Task<DoctorReviewDto> CreateReplyAsync(int id,ReviewReplyRequest r,CancellationToken ct=default)=>WriteAsync(id,r.ExpectedVersion,r.Reply,"create",ct);
    public Task<DoctorReviewDto> UpdateReplyAsync(int id,ReviewReplyRequest r,CancellationToken ct=default)=>WriteAsync(id,r.ExpectedVersion,r.Reply,"update",ct);
    public async Task DeleteReplyAsync(int id,string version,CancellationToken ct=default)=>_ = await WriteAsync(id,version,null,"delete",ct);
}
