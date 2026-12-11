using BookingCare.Domain.Entities;
namespace BookingCare.Application.Interfaces.Security;
public enum PasswordCheck { Failed, Success, RehashNeeded }
public interface IPasswordHasher
{
    string Hash(User user, string password);
    PasswordCheck Verify(User user, string password);
    void VerifyDummy(string password);
}
