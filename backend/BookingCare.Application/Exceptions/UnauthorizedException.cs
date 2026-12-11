namespace BookingCare.Application.Exceptions;

public sealed class UnauthorizedException(string message = "Thông tin xác thực không hợp lệ.", string errorCode = "Unauthorized") : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}
