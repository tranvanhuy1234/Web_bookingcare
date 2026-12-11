using System.Security.Claims;
using BookingCare.Application.Interfaces.Security;
namespace BookingCare.API.Security;
public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;
    public int? UserId => IsAuthenticated && int.TryParse(User?.FindFirstValue("sub"), out var id) ? id : null;
    public Guid? SessionId => IsAuthenticated && Guid.TryParse(User?.FindFirstValue("sid"), out var id) ? id : null;
    public IReadOnlyList<string> Roles => User?.FindAll("role").Select(x => x.Value).Distinct().ToArray() ?? [];
    public bool HasRole(string role) => IsAuthenticated && Roles.Contains(role, StringComparer.Ordinal);
}
