using Microsoft.EntityFrameworkCore;
using OS.Entities;
using OS.Interfaces.Repositories;
using OS.Model;
using OS.Repository.Mapping;
using RolaUzytkownika = OS.Model.RolaUzytkownika;

namespace OS.Repository.Repositories;

internal sealed class ZadanieRepository(OsDbContext context) : IZadanieRepository
{
    public async Task<IReadOnlyList<Zadanie>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await context.Zadania
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return entities.Select(ZadanieMapper.ToModel).ToList();
    }
    public async Task<IReadOnlyList<Zadanie>> GetAllAsync(
        UserContext user,
        bool assignedToMe = false,
        bool createdByMe = false,
        CancellationToken cancellationToken = default)
    {
        var query =  context.Zadania.AsNoTracking();

        if (user.Rola != RolaUzytkownika.Admin)
        {
            query = FindOnlyUserTasks(user, query);
        }

        if (assignedToMe || createdByMe)
        {
            query = query.Where(task =>
                (assignedToMe && task.AssignedToId == user.UserId)
                || (createdByMe && task.CreatedById == user.UserId));
        }

        var entities = await query.ToListAsync(cancellationToken);
        return entities.Select(ZadanieMapper.ToModel).ToList();
    }

    private IQueryable<ZadanieEntity> FindOnlyUserTasks(UserContext user, IQueryable<ZadanieEntity> query)
    {
        query = query.Where(task =>
            task.GrzybobranieId != null
                ? context.GrzybobranieMembers.Any(member =>
                    member.GrzybobranieId == task.GrzybobranieId
                    && member.GrzybiarzId == user.UserId)
                : task.CreatedById == user.UserId || task.AssignedToId == user.UserId);
        return query;
    }

    public async Task<IReadOnlyList<Zadanie>> GetFilteredAsync(
        int userId,
        bool assignedToMe = false,
        bool createdByMe = false,
        CancellationToken cancellationToken = default)
    {
        var entities = await context.Zadania
            .AsNoTracking()
            .Where(task =>
                (assignedToMe && task.AssignedToId == userId)
                || (createdByMe && task.CreatedById == userId))
            .ToListAsync(cancellationToken);

        return entities.Select(ZadanieMapper.ToModel).ToList();
    }

    public async Task<Zadanie?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await context.Zadania
            .AsNoTracking()
            .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);

        return entity is null ? null : ZadanieMapper.ToModel(entity);
    }

    public async Task<Zadanie> AddAsync(Zadanie zadanie, CancellationToken cancellationToken = default)
    {
        var entity = ZadanieMapper.ToNewEntity(zadanie);
        context.Zadania.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        return ZadanieMapper.ToModel(entity);
    }

    public async Task<Zadanie?> UpdateAsync(
        Zadanie zadanie,
        CancellationToken cancellationToken = default,
        bool updateGrzybobranieId = true,
        bool updateAssignedToId = true,
        int? authorizedCreatedById = null)
    {
        var entity = await context.Zadania.SingleOrDefaultAsync(e => e.Id == zadanie.Id, cancellationToken);
        if (entity is null)
        {
            return null;
        }
        if (entity.CreatedById is int createdById
            && createdById != authorizedCreatedById)
        {
            return null;
        }

        var existingGrzybobranieId = entity.GrzybobranieId;
        var existingCreatedById = entity.CreatedById;
        var existingAssignedToId = entity.AssignedToId;
        ZadanieMapper.UpdateEntity(zadanie, entity);
        if (!updateGrzybobranieId)
        {
            entity.GrzybobranieId = existingGrzybobranieId;
        }
        entity.CreatedById = existingCreatedById;
        if (!updateAssignedToId)
        {
            entity.AssignedToId = existingAssignedToId;
        }

        await context.SaveChangesAsync(cancellationToken);

        return ZadanieMapper.ToModel(entity);
    }
}
