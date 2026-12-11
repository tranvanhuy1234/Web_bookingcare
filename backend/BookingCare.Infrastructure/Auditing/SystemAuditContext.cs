using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Models.Auditing;
namespace BookingCare.Infrastructure.Auditing;
public sealed class SystemAuditContext:IAuditContextAccessor
{
    public AuditRequestContext Current {get;}=new(null,null,null,null,null,Guid.NewGuid().ToString("N"));
}
