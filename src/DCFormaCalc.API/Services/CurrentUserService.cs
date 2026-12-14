using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DCFormaCalc.Application.Common.Interfaces;

namespace DCFormaCalc.API.Services;

/// <summary>
/// Resolves the authenticated user identity strictly from validated request claims.
/// </summary>
public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public bool IsAuthenticated =>
        httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true && UserId.HasValue;

    public Guid? UserId
    {
        get
        {
            ClaimsPrincipal? user = httpContextAccessor.HttpContext?.User;
            if (user is null)
            {
                return null;
            }

            string? rawId =
                user.FindFirstValue(ClaimTypes.NameIdentifier) ??
                user.FindFirstValue(JwtRegisteredClaimNames.Sub);

            return Guid.TryParse(rawId, out Guid parsed) && parsed != Guid.Empty ? parsed : null;
        }
    }

    public string? Email =>
        httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Email) ??
        httpContextAccessor.HttpContext?.User?.FindFirstValue(JwtRegisteredClaimNames.Email);
}
