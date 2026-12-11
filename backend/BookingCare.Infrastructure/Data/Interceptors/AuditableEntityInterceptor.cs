using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BookingCare.Infrastructure.Data.Interceptors;

/// <summary>Chỉ quản lý timestamp, không thực hiện audit log hoặc soft delete.</summary>
public sealed class AuditableEntityInterceptor : SaveChangesInterceptor
{
    private static void UpdateTimestamps(DbContext? context)
    {
        if (context is null) return;
        var utcNow = DateTime.UtcNow;
        foreach (var entry in context.ChangeTracker.Entries())
        {
            var createdAt = entry.Metadata.FindProperty("CreatedAt");
            if (entry.State == EntityState.Added && createdAt is not null)
                entry.Property("CreatedAt").CurrentValue = utcNow;

            if (entry.State != EntityState.Modified) continue;
            if (createdAt is not null)
            {
                // Không cho caller ghi đè ngày tạo của bản ghi đã tồn tại.
                entry.Property("CreatedAt").CurrentValue = entry.Property("CreatedAt").OriginalValue;
                entry.Property("CreatedAt").IsModified = false;
            }
            if (entry.Metadata.FindProperty("UpdatedAt") is not null)
            {
                var stamp = utcNow;
                // Serialized Review writes also use this persisted timestamp for event/version identity.
                // Keep it strictly increasing under equal/backward clocks; other modules retain their policy.
                if (entry.Entity is BookingCare.Domain.Entities.Review)
                {
                    var property = entry.Property("UpdatedAt");
                    if (property.OriginalValue is DateTime previous && stamp <= previous) stamp = previous.AddTicks(1);
                    if (property.CurrentValue is DateTime chosen && chosen > stamp) stamp = chosen;
                }
                entry.Property("UpdatedAt").CurrentValue = stamp;
            }
        }
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData, InterceptionResult<int> result)
    {
        UpdateTimestamps(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        UpdateTimestamps(eventData.Context);
        return ValueTask.FromResult(result);
    }
}
