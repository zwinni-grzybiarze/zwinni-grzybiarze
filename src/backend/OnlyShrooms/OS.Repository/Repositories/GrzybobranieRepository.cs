using Microsoft.EntityFrameworkCore;
using OS.Entities;
using OS.Interfaces.Repositories;
using OS.Model;
using OS.Repository.Mapping;
using EntityEventRole = OS.Entities.RolaWGrzybobraniu;
using ModelEventRole = OS.Model.RolaWGrzybobraniu;
using RolaUzytkownika = OS.Model.RolaUzytkownika;

namespace OS.Repository.Repositories;

internal sealed class GrzybobranieRepository(OsDbContext context) : IGrzybobranieRepository
{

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
        if (user.Rola != RolaUzytkownika.Admin)
            query = query.Where(g => context.GrzybobranieMembers.Any(m => m.GrzybobranieId == g.Id && m.GrzybiarzId == user.UserId));
        var items = await query.ToListAsync(cancellationToken);
        return items.Select(GrzybobranieMapper.ToModel).ToList();
    }

    public async Task<Grzybobranie?> GetByIdAsync(int id, UserContext user, CancellationToken cancellationToken = default)
    {
        var query = context.Grzybobrania.AsNoTracking().Where(g => g.Id == id);
        if (user.Rola != RolaUzytkownika.Admin)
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
            Rola = (EntityEventRole)role,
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
        => context.GrzybobranieMembers.AnyAsync(m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId && m.Rola == EntityEventRole.Organizator, cancellationToken);

    public Task<int> CountOrganizersAsync(int grzybobranieId, CancellationToken cancellationToken = default)
        => context.GrzybobranieMembers.CountAsync(
            m => m.GrzybobranieId == grzybobranieId
                && m.Rola == EntityEventRole.Organizator,
            cancellationToken);

    public async Task<bool> UpdateMemberRoleAsync(int grzybobranieId, int grzybiarzId, ModelEventRole role, CancellationToken cancellationToken = default)
    {
        var member = await context.GrzybobranieMembers.SingleOrDefaultAsync(m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId, cancellationToken);
        if (member is null)
            return false;
        member.Rola = (EntityEventRole)role;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<MemberMutationResult> UpdateMemberRoleIfNotLastOrganizerAsync(
        int grzybobranieId,
        int grzybiarzId,
        ModelEventRole role,
        CancellationToken cancellationToken = default)
    {
        var entityRole = (EntityEventRole)role;
        var affected = await QueryMemberWhenAllowed(
                grzybobranieId,
                grzybiarzId,
                allowLastOrganizer: entityRole == EntityEventRole.Organizator)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Rola, entityRole), cancellationToken);

        if (affected > 0)
            DetachTrackedMember(grzybobranieId, grzybiarzId);

        return await ResolveMemberMutationResultAsync(grzybobranieId, grzybiarzId, affected, cancellationToken);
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

    public async Task<MemberMutationResult> RemoveMemberIfNotLastOrganizerAsync(
        int grzybobranieId,
        int grzybiarzId,
        CancellationToken cancellationToken = default)
    {
        var affected = await QueryMemberWhenAllowed(grzybobranieId, grzybiarzId)
            .ExecuteDeleteAsync(cancellationToken);

        if (affected > 0)
            DetachTrackedMember(grzybobranieId, grzybiarzId);

        return await ResolveMemberMutationResultAsync(grzybobranieId, grzybiarzId, affected, cancellationToken);
    }

    private IQueryable<GrzybobranieMemberEntity> QueryMemberWhenAllowed(
        int grzybobranieId,
        int grzybiarzId,
        bool allowLastOrganizer = false)
        => context.GrzybobranieMembers.Where(m =>
            m.GrzybobranieId == grzybobranieId
            && m.GrzybiarzId == grzybiarzId
            && (allowLastOrganizer
                || m.Rola != EntityEventRole.Organizator
                || context.GrzybobranieMembers.Any(other =>
                    other.GrzybobranieId == grzybobranieId
                    && other.GrzybiarzId != grzybiarzId
                    && other.Rola == EntityEventRole.Organizator)));

    private async Task<MemberMutationResult> ResolveMemberMutationResultAsync(
        int grzybobranieId,
        int grzybiarzId,
        int affectedRows,
        CancellationToken cancellationToken)
    {
        if (affectedRows > 0)
            return MemberMutationResult.Success;

        return await IsMemberAsync(grzybobranieId, grzybiarzId, cancellationToken)
            ? MemberMutationResult.LastOrganizer
            : MemberMutationResult.NotFound;
    }

    private void DetachTrackedMember(int grzybobranieId, int grzybiarzId)
    {
        var tracked = context.ChangeTracker.Entries<GrzybobranieMemberEntity>()
            .FirstOrDefault(entry =>
                entry.Entity.GrzybobranieId == grzybobranieId
                && entry.Entity.GrzybiarzId == grzybiarzId);
        if (tracked is not null)
            tracked.State = EntityState.Detached;
    }
}
