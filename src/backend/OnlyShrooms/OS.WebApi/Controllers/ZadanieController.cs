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
[Authorize]
[Route("api/zadania")]
public class ZadanieController(
    IZadanieService service,
    CurrentUserResolver currentUserResolver) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ZadanieResponse>>> GetAll(
        bool assignedToMe = true,
        bool createdByMe = true,
        CancellationToken cancellationToken = default)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var items = await service.GetAllAsync(caller, cancellationToken);
        if (caller.Rola == RolaUzytkownika.Admin)
        {
            return Ok(items.Select(ZadanieDtoMapper.ToResponse).ToArray());
        }
        if (assignedToMe || createdByMe)
            items = items.Where(task => (assignedToMe && task.AssignedToId == caller.UserId)
                || (createdByMe && task.CreatedById == caller.UserId)).ToList();

        return Ok(items.Select(ZadanieDtoMapper.ToResponse).ToArray());
    }

    [HttpGet("{id:int}", Name = "GetZadanie")]
    public async Task<ActionResult<ZadanieResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var item = await service.GetByIdAsync(id, caller, cancellationToken);
        return item is null ? NotFound() : Ok(ZadanieDtoMapper.ToResponse(item));
    }

    [HttpPost]
    public async Task<ActionResult<ZadanieResponse>> Create(CreateZadanieRequest request, CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var model = ZadanieDtoMapper.ToModel(request);
        var created = await service.CreateAsync(model, caller, cancellationToken);
        var response = ZadanieDtoMapper.ToResponse(created);

        return CreatedAtRoute("GetZadanie", new { id = response.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ZadanieResponse>> Update(int id, UpdateZadanieRequest request, CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var updated = await service.UpdateAsync(id, ZadanieDtoMapper.ToModel(request), caller, cancellationToken,
            request.GrzybobranieIdSpecified, request.AssignedToIdSpecified);
        return updated is null ? NotFound() : Ok(ZadanieDtoMapper.ToResponse(updated));
    }
}
