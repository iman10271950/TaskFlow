using System.Security.Claims;
using TaskFlow.Application;
using TaskFlow.Application.Dtos;

namespace TaskFlow.Api;

public static class CurrentUserExtensions
{
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
    {
        var sub = principal.FindFirst("sub")?.Value;
        if (!Guid.TryParse(sub, out var id))
            throw new UnauthorizedException("Invalid token.");

        return new CurrentUser(id, principal.IsInRole("Admin"));
    }
}
