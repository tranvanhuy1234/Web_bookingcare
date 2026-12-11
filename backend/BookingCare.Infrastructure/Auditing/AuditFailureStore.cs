using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Data.Interceptors;
using BookingCare.Infrastructure.Persistence;
using BookingCare.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Infrastructure.Auditing;
// A fresh, isolated tracker with no business entities or audit collector.
// Composition supplies options here; no scope lookup, no service locator and no recursive auditing.
public sealed class AuditFailureStore(string connectionString):IAuditFailureStore
{
    public async Task WriteAsync(AuditLog entry,CancellationToken ct=default)
    {
        var options=new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString).AddInterceptors(new AuditableEntityInterceptor()).Options;
        await using var db=new AppDbContext(options);
        if(entry.UserId is {} user&&!await db.Users.AnyAsync(u=>u.Id==user,ct))entry.UserId=null;
        await using var work=new UnitOfWork(db);
        await work.BeginTransactionAsync(cancellationToken:ct);
        await new AuditLogRepository(db).AddAsync(entry,ct);
        await work.SaveChangesAsync(ct);await work.CommitTransactionAsync(ct);
    }
}
