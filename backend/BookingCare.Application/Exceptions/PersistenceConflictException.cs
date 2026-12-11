namespace BookingCare.Application.Exceptions;

public sealed class PersistenceConflictException(Exception inner) : Exception("Xung đột dữ liệu.", inner);
