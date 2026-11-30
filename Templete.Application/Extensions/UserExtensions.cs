using System.Security.Claims;

namespace Templete.Application.Extensions;

public static class UserExtensions
{
    public static int? GetUserId(this ClaimsPrincipal Claims)
    {
        var userId = int.Parse(Claims.FindFirstValue(ClaimTypes.NameIdentifier));
        return userId;
    }

    public static int? GetUserId(this ClaimsPrincipal claimsPrincipal, IHttpContextAccessor httpContextAccessor)
    {
        // لو لاقيت claims تمام 
        var userIdFromClaims = claimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(userIdFromClaims, out int result))
            return result;
        // لو مفيش claims او مش موجود في claims هجيبها من httpContextAccessor
        if (httpContextAccessor.HttpContext?.Items["CurrentUserId"] is int id)
            return id;

        return null;
    }

    public static string? GetGivenName(this ClaimsPrincipal Claims)
    {
        var givenName = Claims.FindFirstValue(ClaimTypes.GivenName);
        return givenName;
    }
}
