using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using OS.Interfaces.Services;
using OS.Model;
using OS.WebApi.Infrastructure;
using OS.WebApi.Mapping;
using OS.WebApiDto;

namespace OS.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/grzybobrania")]
public class GrzybobranieController(IGrzybobranieService service, CurrentUserResolver currentUserResolver) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<GrzybobranieResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var items = await service.GetAllAsync(caller, cancellationToken);
        return Ok(items.Select(GrzybobranieDtoMapper.ToResponse).ToArray());
    }

    [HttpGet("{id:int}", Name = "GetGrzybobranie")]
    public async Task<ActionResult<GrzybobranieResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var item = await service.GetByIdAsync(id, caller, cancellationToken);
        return item is null ? NotFound() : Ok(GrzybobranieDtoMapper.ToResponse(item));
    }

    [HttpPost]
    public async Task<ActionResult<GrzybobranieResponse>> Create(CreateGrzybobranieRequest request, CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var created = await service.CreateAsync(GrzybobranieDtoMapper.ToModel(request), caller, cancellationToken);
        var response = GrzybobranieDtoMapper.ToResponse(created);

        return CreatedAtRoute("GetGrzybobranie", new { id = response.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<GrzybobranieResponse>> Update(int id, UpdateGrzybobranieRequest request, CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var updated = await service.UpdateAsync(id, GrzybobranieDtoMapper.ToModel(request), caller, cancellationToken);
        return updated is null ? NotFound() : Ok(GrzybobranieDtoMapper.ToResponse(updated));
    }

    [HttpGet("{id:int}/members")]
    public async Task<ActionResult<IReadOnlyList<GrzybobranieMemberResponse>>> GetMembers(int id, CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var members = await service.GetMembersAsync(id, caller, cancellationToken);
        return Ok(members.Select(m => new GrzybobranieMemberResponse
        {
            GrzybiarzId = m.GrzybiarzId,
            Imie = m.Imie,
            Nazwisko = m.Nazwisko,
            Rola = (RolaWGrzybobraniuDto)m.Rola,
            JoinedAtUtc = m.JoinedAtUtc,
        }).ToList());
    }

    [HttpPost("{id:int}/members")]
    public async Task<ActionResult<GrzybobranieMemberResponse>> AddMember(int id, AddGrzybobranieMemberRequest request, CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var member = await service.AddMemberAsync(id, request.GrzybiarzId!.Value, (RolaWGrzybobraniu)request.Rola, caller, cancellationToken);
        var response = (await service.GetMembersAsync(id, caller, cancellationToken)).Single(m => m.GrzybiarzId == member.GrzybiarzId);
        return CreatedAtAction(nameof(GetMembers), new { id }, new GrzybobranieMemberResponse
        {
            GrzybiarzId = response.GrzybiarzId,
            Imie = response.Imie,
            Nazwisko = response.Nazwisko,
            Rola = (RolaWGrzybobraniuDto)response.Rola,
            JoinedAtUtc = response.JoinedAtUtc,
        });
    }

    [HttpPut("{id:int}/members/{grzybiarzId:int}/role")]
    public async Task<IActionResult> UpdateMemberRole(int id, int grzybiarzId, UpdateGrzybobranieMemberRoleRequest request, CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Unauthorized();
        var updated = await service.UpdateMemberRoleAsync(id, grzybiarzId, (RolaWGrzybobraniu)request.Rola, caller, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [HttpDelete("{id:int}/members/{grzybiarzId:int}")]
    public async Task<IActionResult> RemoveMember(int id, int grzybiarzId, CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var removed = await service.RemoveMemberAsync(id, grzybiarzId, caller, cancellationToken);
        return removed ? NoContent() : NotFound();
    }
}
