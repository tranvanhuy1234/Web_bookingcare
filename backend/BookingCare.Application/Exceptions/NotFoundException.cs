namespace BookingCare.Application.Exceptions;

public sealed class NotFoundException(string message = "Không tìm thấy tài nguyên.", string errorCode = "NotFound") : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}
