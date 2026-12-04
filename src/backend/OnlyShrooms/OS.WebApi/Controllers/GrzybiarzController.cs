using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OS.Interfaces.Services;
using OS.Model;
using OS.WebApi.Infrastructure;
using OS.WebApi.Mapping;
using OS.WebApiDto;

namespace OS.WebApi.Controllers;

[ApiController]
[Route("api/grzybiarze")]
[Authorize]
[RequireCurrentUser]
public class GrzybiarzController(
    IGrzybiarzService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GrzybiarzPublicResponse>>> List(
        CancellationToken cancellationToken)
    {
        var items = await service.ListAsync(cancellationToken);
        return Ok(items.Select(GrzybiarzDtoMapper.ToPublicResponse).ToList());
    }

    [HttpGet("me")]
    public ActionResult<GrzybiarzResponse> GetMe(CancellationToken cancellationToken)
    {
        var caller = HttpContext.GetRequiredCurrentUser();

        return Ok(GrzybiarzDtoMapper.ToResponse(caller));
    }

    [HttpPut("me")]
    public async Task<ActionResult<GrzybiarzResponse>> UpdateMe(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var caller = HttpContext.GetRequiredCurrentUser();
        var updated = await service.UpdateProfileAsync(caller.Id, request.Imie, request.Nazwisko, request.Email, cancellationToken);
        return updated is null ? NotFound() : Ok(GrzybiarzDtoMapper.ToResponse(updated));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GrzybiarzPublicResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var item = await service.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(GrzybiarzDtoMapper.ToPublicResponse(item));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<GrzybiarzResponse>> UpdateByAdmin(
        int id,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var caller = HttpContext.GetRequiredCurrentUser();
        if (caller.Rola != RolaUzytkownika.Admin)
            return Forbid();
        var updated = await service.UpdateProfileAsync(id, request.Imie, request.Nazwisko, request.Email, cancellationToken);
        return updated is null ? NotFound() : Ok(GrzybiarzDtoMapper.ToResponse(updated));
    }

    [HttpPut("{id:int}/role")]
    public async Task<ActionResult<GrzybiarzResponse>> UpdateRole(
        int id,
        UpdateGrzybiarzRoleRequest request,
        CancellationToken cancellationToken)
    {
        var caller = HttpContext.GetRequiredUserContext();
        var updated = await service.UpdateRoleAsync(id, (RolaUzytkownika)request.Rola!, caller, cancellationToken);
        return updated is null ? NotFound() : Ok(GrzybiarzDtoMapper.ToResponse(updated));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteByAdmin(int id, CancellationToken cancellationToken)
    {
        var caller = HttpContext.GetRequiredUserContext();
        var deleted = await service.DeleteAsync(id, caller, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
