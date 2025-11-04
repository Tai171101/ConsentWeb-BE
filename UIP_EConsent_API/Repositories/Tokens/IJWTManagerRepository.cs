using UIP_EConsent_API.Entities;
using System.Security.Claims;

namespace UIP_EConsent_API.Repositories.Tokens
{
    public interface IJWTManagerRepository
    {
        Token GenerateToken(string userName);
        Token GenerateRefreshToken(string userName);
        ClaimsPrincipal GetPrincipalFromExpiredToken(string token);
    }
}
