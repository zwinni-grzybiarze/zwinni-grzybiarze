using System.Security.Claims;
using OS.Interfaces.Services;
using OS.Model;

namespace OS.WebApi.Infrastructure;

public sealed class CurrentUserResolver(IGrzybiarzService grzybiarzService)
{
    public async Task<Grzybiarz?> ResolveAsync(ClaimsPrincipal? principal, CancellationToken cancellationToken = default)
    {
        if (principal?.Identity?.IsAuthenticated != true)
            return null;

        var idClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(idClaim, out var userId))
        {
            return await grzybiarzService.GetByIdAsync(userId, cancellationToken);
        }

        return null;
    }

    public async Task<UserContext?> ResolveContextAsync(ClaimsPrincipal? principal, CancellationToken cancellationToken = default)
    {
        var user = await ResolveAsync(principal, cancellationToken);
        return user is null ? null : new UserContext(user.Id, user.Rola);
    }
}
