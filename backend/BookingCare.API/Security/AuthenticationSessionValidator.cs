using System.Security.Claims;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
namespace BookingCare.API.Security;
public sealed class AuthenticationSessionValidator(ITokenService tokens)
{
    public async Task ValidateAsync(TokenValidatedContext context)
    {
        var principal = context.Principal;
        if (!int.TryParse(principal?.FindFirstValue("sub"), out var userId) || !Guid.TryParse(principal?.FindFirstValue("sid"), out var family) ||
            string.IsNullOrEmpty(principal?.FindFirstValue("jti")) || string.IsNullOrEmpty(principal?.FindFirstValue("iat")))
        { context.Fail("Invalid claims."); return; }
        var user = await tokens.ValidateSessionAsync(userId, family, context.HttpContext.RequestAborted);
        if (user is null) { context.Fail("Session unavailable."); return; }
        var claims = principal!.Claims.Where(x => x.Type is not ("role" or "name" or "email_verified" or "active")).ToList();
        claims.AddRange(user.Roles.Select(role => new Claim("role", role)));
        claims.Add(new Claim("name", user.FullName));
        claims.Add(new Claim("active", "true"));
        context.Principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer", "name", "role"));
    }
}
