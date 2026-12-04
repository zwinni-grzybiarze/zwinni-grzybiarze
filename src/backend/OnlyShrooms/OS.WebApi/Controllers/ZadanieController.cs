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
[RequireCurrentUser]
public class ZadanieController(
    IZadanieService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ZadanieResponse>>> GetAll(
        bool assignedToMe = true,
        bool createdByMe = true,
        CancellationToken cancellationToken = default)
    {
        var caller = HttpContext.GetRequiredUserContext();
        var items = await service.GetAllAsync(caller, assignedToMe, createdByMe, cancellationToken);

        return Ok(items.Select(ZadanieDtoMapper.ToResponse).ToArray());
    }

    [HttpGet("{id:int}", Name = "GetZadanie")]
    public async Task<ActionResult<ZadanieResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var caller = HttpContext.GetRequiredUserContext();
        var item = await service.GetByIdAsync(id, caller, cancellationToken);

        return item is null ? NotFound() : Ok(ZadanieDtoMapper.ToResponse(item));
    }

    [HttpPost]
    public async Task<ActionResult<ZadanieResponse>> Create(CreateZadanieRequest request, CancellationToken cancellationToken)
    {
        var caller = HttpContext.GetRequiredUserContext();
        var model = ZadanieDtoMapper.ToModel(request);
        var created = await service.CreateAsync(model, caller, cancellationToken);
        var response = ZadanieDtoMapper.ToResponse(created);

        return CreatedAtRoute("GetZadanie", new { id = response.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ZadanieResponse>> Update(int id, UpdateZadanieRequest request, CancellationToken cancellationToken)
    {
        var caller = HttpContext.GetRequiredUserContext();
        var updated = await service.UpdateAsync(id, ZadanieDtoMapper.ToModel(request), caller, cancellationToken,
            request.GrzybobranieIdSpecified, request.AssignedToIdSpecified);

        return updated is null ? NotFound() : Ok(ZadanieDtoMapper.ToResponse(updated));
    }
}
