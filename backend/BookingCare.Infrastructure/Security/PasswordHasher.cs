using BookingCare.Application.Interfaces.Security;
using BookingCare.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace BookingCare.Infrastructure.Security;

public sealed class PasswordHasher : IPasswordHasher
{
    private static readonly Microsoft.AspNetCore.Identity.PasswordHasher<User> Hasher =
        new(Microsoft.Extensions.Options.Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));
    private static readonly User DummyUser = new();
    private static readonly string DummyHash = Hasher.HashPassword(DummyUser, Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
    public string Hash(User user, string password) => Hasher.HashPassword(user, password);
    public PasswordCheck Verify(User user, string password)
    {
        try
        {
            return Hasher.VerifyHashedPassword(user, user.PasswordHash, password) switch
            {
                PasswordVerificationResult.Success => PasswordCheck.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.RehashNeeded,
                _ => PasswordCheck.Failed
            };
        }
        catch (FormatException) { return PasswordCheck.Failed; }
    }
    public void VerifyDummy(string password) => Hasher.VerifyHashedPassword(DummyUser, DummyHash, password);
}
