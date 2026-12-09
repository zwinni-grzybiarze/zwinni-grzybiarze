using Microsoft.AspNetCore.Mvc;
using OS.Interfaces.Services;
using OS.WebApi.Mapping;
using OS.WebApiDto;

namespace OS.WebApi.Controllers;

[ApiController]
[Route("api/grzybobrania")]
public class GrzybobranieController(IGrzybobranieService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<GrzybobranieResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await service.GetAllAsync(cancellationToken);
        return Ok(items.Select(GrzybobranieDtoMapper.ToResponse).ToArray());
    }

    [HttpGet("{id:int}", Name = "GetGrzybobranie")]
    public async Task<ActionResult<GrzybobranieResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await service.GetByIdAsync(id, cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        var response = GrzybobranieDtoMapper.ToResponse(item);
        var members = await service.GetCzlonkowieAsync(id, cancellationToken) ?? [];
        response.Czlonkowie = members.Select(GrzybiarzDtoMapper.ToResponse).ToList();
        return Ok(response);
    }

    [HttpPost]
    public async Task<ActionResult<GrzybobranieResponse>> Create(CreateGrzybobranieRequest request, CancellationToken cancellationToken)
    {
        var created = await service.CreateAsync(GrzybobranieDtoMapper.ToModel(request), cancellationToken);
        var response = GrzybobranieDtoMapper.ToResponse(created);

        return CreatedAtRoute("GetGrzybobranie", new { id = response.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<GrzybobranieResponse>> Update(int id, UpdateGrzybobranieRequest request, CancellationToken cancellationToken)
    {
        var updated = await service.UpdateAsync(id, GrzybobranieDtoMapper.ToModel(request), cancellationToken);
        if (updated is null)
        {
            return NotFound();
        }

        var response = GrzybobranieDtoMapper.ToResponse(updated);
        var members = await service.GetCzlonkowieAsync(id, cancellationToken) ?? [];
        response.Czlonkowie = members.Select(GrzybiarzDtoMapper.ToResponse).ToList();
        return Ok(response);
    }

    [HttpGet("{id:int}/czlonkowie")]
    public async Task<ActionResult<IEnumerable<GrzybiarzResponse>>> GetCzlonkowie(
        int id,
        CancellationToken cancellationToken)
    {
        var members = await service.GetCzlonkowieAsync(id, cancellationToken);
        return members is null
            ? NotFound()
            : Ok(members.Select(GrzybiarzDtoMapper.ToResponse).ToArray());
    }

    [HttpPost("{id:int}/czlonkowie")]
    public async Task<ActionResult<GrzybiarzResponse>> AddCzlonek(
        int id,
        AddGrzybobranieCzlonekRequest request,
        CancellationToken cancellationToken)
    {
        if (request.GrzybiarzId <= 0)
        {
            return BadRequest(new { message = "grzybiarzId is required." });
        }

        var member = await service.AddCzlonekAsync(id, request.GrzybiarzId, cancellationToken);
        return member is null ? NotFound() : Ok(GrzybiarzDtoMapper.ToResponse(member));
    }

    [HttpDelete("{id:int}/czlonkowie/{grzybiarzId:int}")]
    public async Task<IActionResult> RemoveCzlonek(
        int id,
        int grzybiarzId,
        CancellationToken cancellationToken)
    {
        if (await service.GetByIdAsync(id, cancellationToken) is null)
        {
            return NotFound();
        }

        await service.RemoveCzlonekAsync(id, grzybiarzId, cancellationToken);
        return NoContent();
    }
}
