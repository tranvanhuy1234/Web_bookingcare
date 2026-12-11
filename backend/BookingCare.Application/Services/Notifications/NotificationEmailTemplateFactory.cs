using System.Net;
using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Notifications;
namespace BookingCare.Application.Services.Notifications;
public sealed class NotificationEmailTemplateFactory(AuthSettings settings)
{
    public NotificationEmailTemplate Create()
    {
        var login=settings.FrontendBaseUrl.TrimEnd('/')+"/login";
        const string plain="Xin chào, bạn có một thông báo mới trong tài khoản BookingCare. Vui lòng đăng nhập để kiểm tra thông tin lịch hẹn.";
        return new("BookingCare — Thông báo mới",
            "<!doctype html><html lang=\"vi\"><body style=\"font-family:Arial,sans-serif;max-width:600px;margin:auto;padding:24px\"><h1>BookingCare</h1><p>"+plain+"</p><p><a href=\""+WebUtility.HtmlEncode(login)+"\">Đăng nhập BookingCare</a></p></body></html>",plain+" "+login);
    }
}
