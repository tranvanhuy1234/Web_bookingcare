using BookingCare.Application.Interfaces.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Infrastructure.Persistence;
public sealed class SchedulePersistenceErrors : ISchedulePersistenceErrors
{
    public bool IsConcurrency(Exception error) => error is DbUpdateConcurrencyException;
    public bool IsUnique(Exception error) => Find(error) is { Number: 2601 or 2627 };
    public bool IsForeignKey(Exception error) => Find(error) is { Number: 547 };
    private static SqlException? Find(Exception? e) => e is null ? null : e as SqlException ?? Find(e.InnerException);
}
