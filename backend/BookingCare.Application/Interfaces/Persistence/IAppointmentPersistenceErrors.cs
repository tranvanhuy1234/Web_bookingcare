namespace BookingCare.Application.Interfaces.Persistence;
public interface IAppointmentPersistenceErrors { string? ConflictCode(Exception error); }
