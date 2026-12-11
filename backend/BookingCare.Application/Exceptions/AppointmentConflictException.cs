namespace BookingCare.Application.Exceptions;
public sealed class AppointmentConflictException(string message, string errorCode, IReadOnlyDictionary<string, object>? extensions = null) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
    public IReadOnlyDictionary<string, object> Extensions { get; } = extensions ?? new Dictionary<string, object>();
}
