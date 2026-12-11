namespace BookingCare.Application.Interfaces.Security;
public interface ISecureTokenGenerator
{
    string Generate();
    string Hash(string token);
}
