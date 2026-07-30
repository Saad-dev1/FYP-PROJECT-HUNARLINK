using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HunarLink.Shared.Constants;
using HunarLink.Shared.Exceptions;

namespace HunarLink.Api.Extensions;

/// <summary>
/// Pulls the authenticated user's id and role out of the validated JWT so
/// controllers can pass them to Application services without touching
/// ASP.NET Core auth internals in more than one place.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        // With the default inbound claim mapping, "sub" surfaces as
        // NameIdentifier; fall back to the raw "sub" in case mapping is ever
        // turned off, so this keeps working either way.
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(value, out var id)
            ? id
            : throw new UnauthorizedAppException("Your session is no longer valid. Please log in again.");
    }

    public static string GetRole(this ClaimsPrincipal principal)
        => principal.FindFirstValue(ClaimTypes.Role) ?? RoleConstants.Requester;
}
