using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Infrastructure.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BookingCare.Infrastructure.Security;

public sealed class JwtTokenGenerator(IOptions<JwtOptions> options) : IJwtTokenGenerator
{
    public GeneratedAccessToken Generate(CurrentUserDto user, Guid sessionId, DateTime utcNow)
    {
        var settings = options.Value;
        var expiresAt = utcNow.AddMinutes(settings.AccessTokenExpirationMinutes);
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new("jti", Guid.NewGuid().ToString("N")), new("sid", sessionId.ToString()),
            new("iat", new DateTimeOffset(utcNow).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };
        claims.AddRange(user.Roles.Select(role => new Claim("role", role)));
        var token = new JwtSecurityToken(settings.Issuer, settings.Audience, claims, utcNow, expiresAt,
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SecretKey)), SecurityAlgorithms.HmacSha256));
        return new GeneratedAccessToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
