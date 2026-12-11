using System.Diagnostics;
using BookingCare.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.API.Middlewares;
public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, Security.RefreshTokenCookieManager cookies)
    {
        try { await next(context); }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { context.Abort(); }
        catch (Exception error)
        {
            if (context.Response.HasStarted) throw;
            var (status, code, detail) = error switch
            {
                BadHttpRequestException { StatusCode: 413 } when context.Request.Path.StartsWithSegments("/api/chat") => (413,"ATTACHMENT_TOO_LARGE","Tệp vượt dung lượng cho phép."),
                FileUploadException e => (e.StatusCode, e.ErrorCode, e.Message),
                BadHttpRequestException { StatusCode: 413 } => (413, context.Request.Path.StartsWithSegments("/api/admin/specialties") ? "SPECIALTY_IMAGE_TOO_LARGE" : "INVALID_AVATAR_FILE", "Ảnh vượt dung lượng cho phép."),
                ValidationException e => (400, e.ErrorCode, e.Message),
                UnauthorizedException e => (401, e.ErrorCode, e.Message),
                ForbiddenException e => (403, e.ErrorCode, e.Message),
                AppointmentConflictException e => (409,e.ErrorCode,e.Message),
                ConflictException e => (409, e.ErrorCode, e.Message),
                PersistenceConflictException => (409, "Conflict", "Không thể tạo tài khoản với thông tin đã cung cấp."),
                NotFoundException e => (404, e.ErrorCode, e.Message),
                DbUpdateConcurrencyException => (409, "ConcurrencyConflict", "Dữ liệu đã thay đổi. Vui lòng thử lại."),
                _ => (500, "InternalError", "Đã xảy ra lỗi hệ thống. Vui lòng thử lại.")
            };
            // Không log exception.ToString(), payload, query, cookie hoặc token.
            if (status >= 500) logger.LogError("Request failed. FailureType={FailureType}; TraceId={TraceId}", error.GetType().Name, context.TraceIdentifier);
            if (status == 401 && context.Request.Path.StartsWithSegments("/api/auth"))
                cookies.Clear(context);
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/problem+json";
            var problem = new ProblemDetails { Status = status, Title = code, Detail = detail, Type = "about:blank" };
            if(error is AppointmentConflictException appointmentError)
                foreach(var extension in appointmentError.Extensions) problem.Extensions[extension.Key]=extension.Value;
            problem.Extensions["errorCode"] = code;
            problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;
            await context.Response.WriteAsJsonAsync(problem, context.RequestAborted);
        }
    }
}
