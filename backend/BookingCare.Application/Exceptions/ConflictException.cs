namespace BookingCare.Application.Exceptions;

public sealed class ConflictException(string message = "Không thể tạo tài khoản với thông tin đã cung cấp.", string errorCode = "Conflict") : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}
