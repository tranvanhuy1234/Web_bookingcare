namespace BookingCare.Application.Interfaces.Security;
public interface ICurrentUserService
{
    int? UserId { get; }
    Guid? SessionId { get; }
    bool IsAuthenticated { get; }
    IReadOnlyList<string> Roles { get; }
    bool HasRole(string role);
}
