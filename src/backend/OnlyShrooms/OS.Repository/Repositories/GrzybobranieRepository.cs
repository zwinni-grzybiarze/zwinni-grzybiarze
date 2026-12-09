using Microsoft.EntityFrameworkCore;
using OS.Entities;
using OS.Interfaces.Repositories;
using OS.Model;
using OS.Repository.Mapping;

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

    public async Task<IReadOnlyList<Grzybiarz>> GetCzlonkowieAsync(
        int grzybobranieId,
        CancellationToken cancellationToken = default)
    {
        var entities = await context.GrzybobranieCzlonkowie
            .AsNoTracking()
            .Where(c => c.GrzybobranieId == grzybobranieId)
            .Join(
                context.Grzybiarze.AsNoTracking(),
                c => c.GrzybiarzId,
                g => g.Id,
                (_, grzybiarz) => grzybiarz)
            .OrderBy(g => g.Nazwisko)
            .ThenBy(g => g.Imie)
            .ToListAsync(cancellationToken);

        return entities.Select(GrzybiarzMapper.ToModel).ToList();
    }

    public Task<bool> IsCzlonekAsync(
        int grzybobranieId,
        int grzybiarzId,
        CancellationToken cancellationToken = default)
        => context.GrzybobranieCzlonkowie
            .AsNoTracking()
            .AnyAsync(
                c => c.GrzybobranieId == grzybobranieId && c.GrzybiarzId == grzybiarzId,
                cancellationToken);

    public async Task<bool> AddCzlonekAsync(
        int grzybobranieId,
        int grzybiarzId,
        CancellationToken cancellationToken = default)
    {
        var exists = await context.GrzybobranieCzlonkowie.AnyAsync(
            c => c.GrzybobranieId == grzybobranieId && c.GrzybiarzId == grzybiarzId,
            cancellationToken);
        if (exists)
        {
            return false;
        }

        context.GrzybobranieCzlonkowie.Add(new GrzybobranieCzlonekEntity
        {
            GrzybobranieId = grzybobranieId,
            GrzybiarzId = grzybiarzId,
        });
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RemoveCzlonekAsync(
        int grzybobranieId,
        int grzybiarzId,
        CancellationToken cancellationToken = default)
    {
        var entity = await context.GrzybobranieCzlonkowie.SingleOrDefaultAsync(
            c => c.GrzybobranieId == grzybobranieId && c.GrzybiarzId == grzybiarzId,
            cancellationToken);
        if (entity is null)
        {
            return false;
        }

        context.GrzybobranieCzlonkowie.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
