using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using BookingCare.Application.Interfaces.Security;

namespace BookingCare.Infrastructure.Security;

public sealed class SecureTokenGenerator : ISecureTokenGenerator
{
    public string Generate() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    public string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
