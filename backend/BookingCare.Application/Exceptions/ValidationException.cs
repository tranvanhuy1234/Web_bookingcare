namespace BookingCare.Application.Exceptions;

public sealed class ValidationException(string message = "Dữ liệu không hợp lệ.", string errorCode = "Validation") : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}
