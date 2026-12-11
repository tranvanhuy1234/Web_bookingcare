namespace BookingCare.Application.Interfaces.Persistence;
public interface ISchedulePersistenceErrors
{
    bool IsConcurrency(Exception error);
    bool IsUnique(Exception error);
    bool IsForeignKey(Exception error);
}
