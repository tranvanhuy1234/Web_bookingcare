namespace BookingCare.Application.Exceptions;

public sealed class ForbiddenException(string message = "Bạn không có quyền thực hiện thao tác này.", string errorCode = "Forbidden") : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}
