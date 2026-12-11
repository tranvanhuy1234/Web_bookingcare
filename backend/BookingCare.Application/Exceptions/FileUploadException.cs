namespace BookingCare.Application.Exceptions;
public sealed class FileUploadException(int statusCode, string message, string errorCode = "INVALID_AVATAR_FILE") : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
    public int StatusCode { get; } = statusCode;
}

