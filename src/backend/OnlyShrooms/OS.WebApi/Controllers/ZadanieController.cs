using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OS.Interfaces.Services;
using OS.Model;
using OS.WebApi.Mapping;
using OS.WebApiDto;

namespace OS.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/zadania")]
public class ZadanieController(
    IZadanieService service,
    IGrzybiarzService grzybiarzService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ZadanieResponse>>> GetAll(
        bool assignedToMe = true,
        bool createdByMe = true,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Zadanie> items;
        if (assignedToMe || createdByMe)
        {
            var email = User.FindFirst(ClaimTypes.Email)?.Value;
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ForbiddenException("A registered user profile is required to filter tasks.");
            }

            var user = await grzybiarzService.GetByEmailAsync(email, cancellationToken);
            if (user is null)
            {
                throw new ForbiddenException("A registered user profile is required to filter tasks.");
            }

            items = await service.GetFilteredAsync(
                user.Id,
                assignedToMe,
                createdByMe,
                cancellationToken);
        }
        else
        {
            items = await service.GetAllAsync(cancellationToken);
        }

        return Ok(items.Select(ZadanieDtoMapper.ToResponse).ToArray());
    }

    [HttpGet("{id:int}", Name = "GetZadanie")]
    public async Task<ActionResult<ZadanieResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await service.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(ZadanieDtoMapper.ToResponse(item));
    }

    [HttpPost]
    public async Task<ActionResult<ZadanieResponse>> Create(CreateZadanieRequest request, CancellationToken cancellationToken)
    {
        var email = User.FindFirst(ClaimTypes.Email)?.Value;
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ForbiddenException("A registered user profile is required to create a task.");
        }

        var creator = await grzybiarzService.GetByEmailAsync(email, cancellationToken);
        if (creator is null)
        {
            throw new ForbiddenException("A registered user profile is required to create a task.");
        }

        var model = ZadanieDtoMapper.ToModel(request);
        model.CreatedById = creator.Id;
        var created = await service.CreateAsync(model, cancellationToken);
        var response = ZadanieDtoMapper.ToResponse(created);

        return CreatedAtRoute("GetZadanie", new { id = response.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ZadanieResponse>> Update(int id, UpdateZadanieRequest request, CancellationToken cancellationToken)
    {
        int? callerGrzybiarzId = null;
        var email = User.FindFirst(ClaimTypes.Email)?.Value;
        if (!string.IsNullOrWhiteSpace(email))
        {
            callerGrzybiarzId = (await grzybiarzService.GetByEmailAsync(email, cancellationToken))?.Id;
        }

        var updated = await service.UpdateAsync(
            id,
            ZadanieDtoMapper.ToModel(request),
            cancellationToken,
            request.GrzybobranieIdSpecified,
            request.AssignedToIdSpecified,
            callerGrzybiarzId);
        return updated is null ? NotFound() : Ok(ZadanieDtoMapper.ToResponse(updated));
    }
}
