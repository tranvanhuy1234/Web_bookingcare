namespace BookingCare.Domain.Common;

public abstract class SoftDeletableEntity<TKey> : AuditableEntity<TKey> where TKey : struct
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}
