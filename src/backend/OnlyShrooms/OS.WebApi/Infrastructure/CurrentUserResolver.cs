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
}
