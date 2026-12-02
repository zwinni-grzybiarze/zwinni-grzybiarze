using Microsoft.EntityFrameworkCore;
using OS.Entities;
using OS.Interfaces.Repositories;
using OS.Model;
using OS.Repository.Mapping;
using ModelEventRole = OS.Model.RolaWGrzybobraniu;

namespace OS.Repository.Repositories;

internal sealed class GrzybobranieRepository(OsDbContext context) : IGrzybobranieRepository
{
    public async Task<IReadOnlyList<Grzybobranie>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await context.Grzybobrania
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return entities.Select(GrzybobranieMapper.ToModel).ToList();
    }

    public async Task<Grzybobranie?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await context.Grzybobrania
            .AsNoTracking()
            .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);

        return entity is null ? null : GrzybobranieMapper.ToModel(entity);
    }

    public async Task<Grzybobranie> AddAsync(Grzybobranie grzybobranie, CancellationToken cancellationToken = default)
    {
        var entity = GrzybobranieMapper.ToNewEntity(grzybobranie);
        context.Grzybobrania.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        return GrzybobranieMapper.ToModel(entity);
    }

    public async Task<Grzybobranie?> UpdateAsync(Grzybobranie grzybobranie, CancellationToken cancellationToken = default)
    {
        var entity = await context.Grzybobrania.SingleOrDefaultAsync(e => e.Id == grzybobranie.Id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        GrzybobranieMapper.UpdateEntity(grzybobranie, entity);
        await context.SaveChangesAsync(cancellationToken);

        return GrzybobranieMapper.ToModel(entity);
    }

    public async Task<IReadOnlyList<Grzybobranie>> GetAllAsync(UserContext user, CancellationToken cancellationToken = default)
    {
        var query = context.Grzybobrania.AsNoTracking();
        if (user.Rola != OS.Model.RolaUzytkownika.Admin)
            query = query.Where(g => context.GrzybobranieMembers.Any(m => m.GrzybobranieId == g.Id && m.GrzybiarzId == user.UserId));
        var items = await query.ToListAsync(cancellationToken);
        return items.Select(GrzybobranieMapper.ToModel).ToList();
    }

    public async Task<Grzybobranie?> GetByIdAsync(int id, UserContext user, CancellationToken cancellationToken = default)
    {
        var query = context.Grzybobrania.AsNoTracking().Where(g => g.Id == id);
        if (user.Rola != OS.Model.RolaUzytkownika.Admin)
            query = query.Where(g => context.GrzybobranieMembers.Any(m => m.GrzybobranieId == g.Id && m.GrzybiarzId == user.UserId));
        var entity = await query.SingleOrDefaultAsync(cancellationToken);
        return entity is null ? null : GrzybobranieMapper.ToModel(entity);
    }

    public async Task<GrzybobranieMember> AddMemberAsync(int grzybobranieId, int grzybiarzId, ModelEventRole role, CancellationToken cancellationToken = default)
    {
        var entity = new GrzybobranieMemberEntity
        {
            GrzybobranieId = grzybobranieId,
            GrzybiarzId = grzybiarzId,
            Rola = (OS.Entities.RolaWGrzybobraniu)role,
            JoinedAtUtc = DateTime.UtcNow,
        };
        context.GrzybobranieMembers.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return new GrzybobranieMember { GrzybobranieId = grzybobranieId, GrzybiarzId = grzybiarzId, Rola = role, JoinedAtUtc = entity.JoinedAtUtc };
    }

    public async Task<IReadOnlyList<GrzybobranieMember>> GetMembersAsync(int grzybobranieId, CancellationToken cancellationToken = default)
    {
        var rows = await (from membership in context.GrzybobranieMembers.AsNoTracking()
                          join user in context.Grzybiarze.AsNoTracking() on membership.GrzybiarzId equals user.Id
                          where membership.GrzybobranieId == grzybobranieId
                          orderby membership.JoinedAtUtc
                          select new { Membership = membership, user.Imie, user.Nazwisko })
            .ToListAsync(cancellationToken);
        return rows.Select(row => new GrzybobranieMember
        {
            GrzybobranieId = row.Membership.GrzybobranieId,
            GrzybiarzId = row.Membership.GrzybiarzId,
            Imie = row.Imie,
            Nazwisko = row.Nazwisko,
            Rola = (ModelEventRole)row.Membership.Rola,
            JoinedAtUtc = row.Membership.JoinedAtUtc,
        }).ToList();
    }

    public Task<bool> IsMemberAsync(int grzybobranieId, int grzybiarzId, CancellationToken cancellationToken = default)
        => context.GrzybobranieMembers.AnyAsync(m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId, cancellationToken);

    public Task<bool> IsOrganizerAsync(int grzybobranieId, int grzybiarzId, CancellationToken cancellationToken = default)
        => context.GrzybobranieMembers.AnyAsync(m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId && m.Rola == OS.Entities.RolaWGrzybobraniu.Organizator, cancellationToken);

    public Task<int> CountOrganizersAsync(int grzybobranieId, CancellationToken cancellationToken = default)
        => context.GrzybobranieMembers.CountAsync(
            m => m.GrzybobranieId == grzybobranieId
                && m.Rola == OS.Entities.RolaWGrzybobraniu.Organizator,
            cancellationToken);

    public async Task<bool> UpdateMemberRoleAsync(int grzybobranieId, int grzybiarzId, ModelEventRole role, CancellationToken cancellationToken = default)
    {
        var member = await context.GrzybobranieMembers.SingleOrDefaultAsync(m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId, cancellationToken);
        if (member is null)
            return false;
        member.Rola = (OS.Entities.RolaWGrzybobraniu)role;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RemoveMemberAsync(int grzybobranieId, int grzybiarzId, CancellationToken cancellationToken = default)
    {
        var member = await context.GrzybobranieMembers.SingleOrDefaultAsync(
            m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId,
            cancellationToken);
        if (member is null)
            return false;
        context.GrzybobranieMembers.Remove(member);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
