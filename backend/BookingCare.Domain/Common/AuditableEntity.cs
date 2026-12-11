namespace BookingCare.Domain.Common;

public abstract class AuditableEntity<TKey> : BaseEntity<TKey> where TKey : struct
{
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
