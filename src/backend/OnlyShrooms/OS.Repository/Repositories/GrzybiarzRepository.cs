using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OS.Entities;
using OS.Interfaces.Repositories;
using OS.Model;
using OS.Repository.Mapping;
using EntityEventRole = OS.Entities.RolaWGrzybobraniu;
using EntityUserRole = OS.Entities.RolaUzytkownika;
using ModelUserRole = OS.Model.RolaUzytkownika;

namespace OS.Repository.Repositories;

internal sealed class GrzybiarzRepository(OsDbContext context)
    : IGrzybiarzRepository
{
    private const int SqliteConstraintErrorCode = 19;
    private const int SqliteConstraintUniqueExtendedErrorCode = 2067;

    public async Task<IReadOnlyList<Grzybiarz>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var entities = await context.Grzybiarze
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return entities.Select(GrzybiarzMapper.ToModel).ToList();
    }

    public async Task<Grzybiarz> AddAsync(
        Grzybiarz grzybiarz,
        CancellationToken cancellationToken = default)
    {
        var existingGrzybiarz = await FindExistingAsync(grzybiarz, cancellationToken);
        if (existingGrzybiarz is not null)
        {
            return existingGrzybiarz;
        }

        var entity = GrzybiarzMapper.ToNewEntity(grzybiarz);
        context.Grzybiarze.Add(entity);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return GrzybiarzMapper.ToModel(entity);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            context.ChangeTracker.Clear();

            var createdByConcurrentRequest = await FindExistingAsync(grzybiarz, cancellationToken);
            if (createdByConcurrentRequest is null)
            {
                throw;
            }

            return createdByConcurrentRequest;
        }
    }

    public async Task<(Grzybiarz User, bool Created, bool AlreadyConfirmed)> UpsertUnconfirmedAsync(
        Grzybiarz candidate,
        CancellationToken cancellationToken = default)
    {
        var existing = await context.Grzybiarze
            .SingleOrDefaultAsync(user => user.Email == candidate.Email, cancellationToken);

        if (existing is not null)
        {
            if (existing.EmailConfirmed)
                return (GrzybiarzMapper.ToModel(existing), Created: false, AlreadyConfirmed: true);

            GrzybiarzMapper.ApplyUnconfirmedRegistration(existing, candidate);
            await context.SaveChangesAsync(cancellationToken);
            return (GrzybiarzMapper.ToModel(existing), Created: false, AlreadyConfirmed: false);
        }

        var entity = GrzybiarzMapper.ToNewEntity(candidate);
        context.Grzybiarze.Add(entity);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return (GrzybiarzMapper.ToModel(entity), Created: true, AlreadyConfirmed: false);
        }
        catch (DbUpdateException)
        {
            context.ChangeTracker.Clear();

            var winner = await context.Grzybiarze
                .SingleOrDefaultAsync(user => user.Email == candidate.Email, cancellationToken);
            if (winner is null)
                throw;

            if (winner.EmailConfirmed)
                return (GrzybiarzMapper.ToModel(winner), Created: false, AlreadyConfirmed: true);

            GrzybiarzMapper.ApplyUnconfirmedRegistration(winner, candidate);
            await context.SaveChangesAsync(cancellationToken);
            return (GrzybiarzMapper.ToModel(winner), Created: false, AlreadyConfirmed: false);
        }
    }

    public async Task<Grzybiarz> UpdateAsync(
        Grzybiarz grzybiarz,
        CancellationToken cancellationToken = default)
    {
        var entity = await context.Grzybiarze
                         .SingleOrDefaultAsync(user => user.Id == grzybiarz.Id, cancellationToken)
                     ?? throw new InvalidOperationException($"Grzybiarz {grzybiarz.Id} not found.");

        GrzybiarzMapper.UpdateEntity(grzybiarz, entity);

        await context.SaveChangesAsync(cancellationToken);
        return GrzybiarzMapper.ToModel(entity);
    }

    public async Task<(UpdateGrzybiarzRoleResult Result, Grzybiarz? User)> UpdateRoleIfNotLastAdminAsync(
        int id,
        ModelUserRole role,
        CancellationToken cancellationToken = default)
    {
        var entityRole = (EntityUserRole)role;

        var query = context.Grzybiarze.Where(user => user.Id == id);
        if (entityRole != EntityUserRole.Admin)
            query = WhereNotLastAdmin(query, id);

        var affectedRows = await query.ExecuteUpdateAsync(
                s => s.SetProperty(user => user.Rola, entityRole),
                cancellationToken);

        if (affectedRows > 0)
        {
            DetachTracked(id);
            var updated = await GetByIdAnyStatusAsync(id, cancellationToken);
            return updated is null
                ? (UpdateGrzybiarzRoleResult.NotFound, null)
                : (UpdateGrzybiarzRoleResult.Updated, updated);
        }

        var exists = await context.Grzybiarze.AnyAsync(user => user.Id == id, cancellationToken);
        return (exists ? UpdateGrzybiarzRoleResult.LastAdmin : UpdateGrzybiarzRoleResult.NotFound, null);
    }

    public async Task<DeleteGrzybiarzResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var query = context.Grzybiarze.Where(user => user.Id == id);
        query = WhereNotLastAdmin(query, id);
        query = WhereNotSoleOrganizer(query, id);

        if (await query.ExecuteDeleteAsync(cancellationToken) > 0)
        {
            DetachTracked(id);
            return DeleteGrzybiarzResult.Deleted;
        }

        var rola = await context.Grzybiarze
            .Where(user => user.Id == id)
            .Select(user => (EntityUserRole?)user.Rola)
            .SingleOrDefaultAsync(cancellationToken);

        if (rola is null)
            return DeleteGrzybiarzResult.NotFound;

        if (rola == EntityUserRole.Admin && !await HasOtherAdminAsync(id, cancellationToken))
            return DeleteGrzybiarzResult.LastAdmin;


        return DeleteGrzybiarzResult.SoleOrganizer;
    }

    private void DetachTracked(int id)
    {
        var tracked = context.ChangeTracker.Entries<GrzybiarzEntity>()
            .FirstOrDefault(entry => entry.Entity.Id == id);
        if (tracked is not null)
            tracked.State = EntityState.Detached;
    }

    public async Task DeleteIfUnconfirmedTokenAsync(
        int id,
        string expectedTokenHash,
        CancellationToken cancellationToken = default)
    {
        var entity = await context.Grzybiarze
            .SingleOrDefaultAsync(
                user => user.Id == id
                        && !user.EmailConfirmed
                        && user.EmailConfirmationTokenHash == expectedTokenHash,
                cancellationToken);
        if (entity is null)
            return;

        context.Grzybiarze.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Grzybiarz?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var result = await context.Grzybiarze
            .AsNoTracking()
            .SingleOrDefaultAsync(
                user => user.Email == email,
                cancellationToken);
        return result is null ? null : GrzybiarzMapper.ToModel(result);
    }

    public async Task<Grzybiarz?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await context.Grzybiarze
            .AsNoTracking()
            .SingleOrDefaultAsync(
                user => user.Id == id && user.EmailConfirmed,
                cancellationToken);
        return result is null ? null : GrzybiarzMapper.ToModel(result);
    }

    public async Task<Grzybiarz?> GetByIdAnyStatusAsync(int id, CancellationToken cancellationToken = default)
    {
        var result = await context.Grzybiarze.AsNoTracking()
            .SingleOrDefaultAsync(user => user.Id == id, cancellationToken);
        return result is null ? null : GrzybiarzMapper.ToModel(result);
    }

    public async Task<Grzybiarz?> GetByPendingEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var result = await context.Grzybiarze.AsNoTracking()
            .SingleOrDefaultAsync(user => user.PendingEmail == email, cancellationToken);
        return result is null ? null : GrzybiarzMapper.ToModel(result);
    }

    public async Task<Grzybiarz?> GetByGoogleSubjectAsync(
        string googleSubject,
        CancellationToken cancellationToken = default)
    {
        var result = await context.Grzybiarze
            .AsNoTracking()
            .SingleOrDefaultAsync(
                user => user.GoogleSubject == googleSubject,
                cancellationToken);
        return result is null ? null : GrzybiarzMapper.ToModel(result);
    }

    public async Task<IReadOnlyList<Grzybiarz>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var entities = await context.Grzybiarze
            .AsNoTracking()
            .Where(user => user.EmailConfirmed)
            .OrderBy(user => user.Nazwisko)
            .ThenBy(user => user.Imie)
            .ToListAsync(cancellationToken);
        return entities.Select(GrzybiarzMapper.ToModel).ToList();
    }

    public async Task<Grzybiarz?> GetByEmailConfirmationTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        var result = await context.Grzybiarze
            .AsNoTracking()
            .SingleOrDefaultAsync(
                user => user.EmailConfirmationTokenHash == tokenHash,
                cancellationToken);
        return result is null ? null : GrzybiarzMapper.ToModel(result);
    }

    public async Task<Grzybiarz?> GetByPasswordResetTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        var result = await context.Grzybiarze
            .AsNoTracking()
            .SingleOrDefaultAsync(
                user => user.PasswordResetTokenHash == tokenHash,
                cancellationToken);
        return result is null ? null : GrzybiarzMapper.ToModel(result);
    }

    private async Task<Grzybiarz?> FindExistingAsync(
        Grzybiarz grzybiarz,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(grzybiarz.GoogleSubject))
        {
            var bySubject = await GetByGoogleSubjectAsync(grzybiarz.GoogleSubject, cancellationToken);
            if (bySubject is not null)
            {
                return bySubject;
            }
        }

        return await GetByEmailAsync(grzybiarz.Email, cancellationToken);
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
        => exception.InnerException is SqliteException
        {
            SqliteErrorCode: SqliteConstraintErrorCode,
            SqliteExtendedErrorCode: SqliteConstraintUniqueExtendedErrorCode,
        };

    private IQueryable<GrzybiarzEntity> WhereNotLastAdmin(IQueryable<GrzybiarzEntity> query,
        int id) =>
        query.Where(user =>
            user.Rola != EntityUserRole.Admin
            || context.Grzybiarze.Any(other =>
                other.Id != id
                && other.EmailConfirmed
                && other.Rola == EntityUserRole.Admin));

    private IQueryable<GrzybiarzEntity> WhereNotSoleOrganizer(IQueryable<GrzybiarzEntity> query,
        int id) =>
        query.Where(user => !context.GrzybobranieMembers.Any(member =>
            member.GrzybiarzId == id
            && member.Rola == EntityEventRole.Organizator
            && !context.GrzybobranieMembers.Any(other =>
                other.Rola == EntityEventRole.Organizator
                && other.GrzybiarzId != id
                && other.GrzybobranieId == member.GrzybobranieId)));

    private Task<bool> HasOtherAdminAsync(int id, CancellationToken ct) => context.Grzybiarze.AnyAsync(other =>
            other.Id != id
            && other.EmailConfirmed
            && other.Rola == EntityUserRole.Admin,
        ct);

}
