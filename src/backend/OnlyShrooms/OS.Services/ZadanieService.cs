using Microsoft.Extensions.Logging;
using OS.Interfaces.Repositories;
using OS.Interfaces.Services;
using OS.Model;

namespace OS.Services;

internal sealed class ZadanieService(
    IZadanieRepository repository,
    IGrzybobranieRepository grzybobranieRepository,
    IGrzybiarzRepository grzybiarzRepository,
    IZadanieAssignmentNotifier assignmentNotifier,
    ILogger<ZadanieService> logger) : IZadanieService
{
    public Task<IReadOnlyList<Zadanie>> GetAllAsync(
        UserContext user,
        bool assignedToMe = false,
        bool createdByMe = false,
        CancellationToken cancellationToken = default)
        => repository.GetAllAsync(user, assignedToMe, createdByMe, cancellationToken);

    public async Task<Zadanie?> GetByIdAsync(int id, UserContext user, CancellationToken cancellationToken = default)
    {
        var task = await repository.GetByIdAsync(id, cancellationToken);
        return task is not null && await CanViewAsync(task, user, cancellationToken) ? task : null;
    }

    public async Task<Zadanie> CreateAsync(Zadanie zadanie, UserContext user, CancellationToken cancellationToken = default)
    {
        var newTask = new Zadanie
        {
            Nazwa = zadanie.Nazwa,
            Opis = zadanie.Opis,
            GrzybobranieId = zadanie.GrzybobranieId,
            AssignedToId = zadanie.AssignedToId,
            CreatedById = user.UserId,
            Status = zadanie.Status,
        };
        if (newTask.GrzybobranieId is { } eventId
            && await grzybobranieRepository.GetByIdAsync(eventId, cancellationToken) is null)
            throw new ValidationFailedException($"Grzybobranie {eventId} nie istnieje.");
        if (newTask.GrzybobranieId is { } eventIdForMembership
            && user.Rola != RolaUzytkownika.Admin
            && !await grzybobranieRepository.IsMemberAsync(eventIdForMembership, user.UserId, cancellationToken))
            throw new ForbiddenException("Tylko uczestnik grzybobrania może dodawać do niego zadania.");
        return await CreateAsync(newTask, cancellationToken);
    }

    public async Task<Zadanie?> UpdateAsync(int id, Zadanie zadanie, UserContext user, CancellationToken cancellationToken = default, bool updateGrzybobranieId = true, bool updateAssignedToId = true)
    {
        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
            return null;
        if (!await CanManageAsync(existing, user, cancellationToken))
            throw new ForbiddenException("Nie masz uprawnień do edycji tego zadania.");
        if (updateGrzybobranieId && zadanie.GrzybobranieId is { } targetEvent)
        {
            if (await grzybobranieRepository.GetByIdAsync(targetEvent, cancellationToken) is null)
                throw new ValidationFailedException($"Grzybobranie {targetEvent} nie istnieje.");
            if (user.Rola != RolaUzytkownika.Admin
                && !await grzybobranieRepository.IsMemberAsync(targetEvent, user.UserId, cancellationToken))
                throw new ForbiddenException("Tylko uczestnik grzybobrania może przypisywać do niego zadania.");
        }
        return await UpdateAsync(id, zadanie, cancellationToken,
            updateGrzybobranieId,
            updateAssignedToId,
            authorizedCreatedById: existing.CreatedById);
    }

    private async Task<bool> CanViewAsync(Zadanie task, UserContext user, CancellationToken cancellationToken)
    {
        if (user.Rola == RolaUzytkownika.Admin)
            return true;
        if (task.GrzybobranieId is { } eventId)
            return await grzybobranieRepository.IsMemberAsync(eventId, user.UserId, cancellationToken);
        return task.CreatedById == user.UserId || task.AssignedToId == user.UserId;
    }

    private async Task<bool> CanManageAsync(Zadanie task, UserContext user, CancellationToken cancellationToken)
    {
        if (user.Rola == RolaUzytkownika.Admin)
            return true;
        if (task.GrzybobranieId is { } eventId)
            return await grzybobranieRepository.IsMemberAsync(eventId, user.UserId, cancellationToken);
        return task.CreatedById == user.UserId;
    }

    public Task<IReadOnlyList<Zadanie>> GetFilteredAsync(
        int userId,
        bool assignedToMe,
        bool createdByMe,
        CancellationToken cancellationToken = default)
        => repository.GetFilteredAsync(userId, assignedToMe, createdByMe, cancellationToken);

    public Task<Zadanie?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => repository.GetByIdAsync(id, cancellationToken);

    public async Task<Zadanie> CreateAsync(Zadanie zadanie, CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(zadanie);
        normalized.Id = 0;
        await ValidateCreatedByAsync(normalized.CreatedById, cancellationToken);
        await ValidateGrzybobranieAsync(normalized.GrzybobranieId, cancellationToken);
        await ValidateAssignedToAsync(
            normalized.AssignedToId,
            normalized.GrzybobranieId,
            cancellationToken);

        var created = await repository.AddAsync(normalized, cancellationToken);
        await NotifyIfAssignedAsync(created, previousAssignedToId: null, cancellationToken);
        return created;
    }

    public async Task<Zadanie?> UpdateAsync(
        int id,
        Zadanie zadanie,
        CancellationToken cancellationToken = default,
        bool updateGrzybobranieId = true,
        bool updateAssignedToId = true,
        int? authorizedCreatedById = null)
    {
        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return null;
        }
        if (existing.CreatedById is { } createdById
            && createdById != authorizedCreatedById)
        {
            throw new ForbiddenException("You are not allowed to edit this task.");
        }

        var previousAssignedToId = existing.AssignedToId;
        var normalized = Normalize(zadanie);
        normalized.Id = id;

        if (normalized.Status == ZadanieStatus.Zarchiwizowane)
        {
            normalized.GrzybobranieId = existing.GrzybobranieId;
            updateGrzybobranieId = true;
        }

        if (updateGrzybobranieId)
        {
            await ValidateGrzybobranieAsync(normalized.GrzybobranieId, cancellationToken);
        }

        var effectiveGrzybobranieId = updateGrzybobranieId
            ? normalized.GrzybobranieId
            : existing.GrzybobranieId;
        var effectiveAssignedToId = updateAssignedToId
            ? normalized.AssignedToId
            : existing.AssignedToId;

        if (updateAssignedToId || updateGrzybobranieId)
        {
            await ValidateAssignedToAsync(
                effectiveAssignedToId,
                effectiveGrzybobranieId,
                cancellationToken);
        }

        var updated = await repository.UpdateAsync(
            normalized,
            cancellationToken,
            updateGrzybobranieId,
            updateAssignedToId,
            authorizedCreatedById);

        if (updated is not null && updateAssignedToId)
        {
            await NotifyIfAssignedAsync(updated, previousAssignedToId, cancellationToken);
        }

        return updated;
    }

    private async Task NotifyIfAssignedAsync(
        Zadanie zadanie,
        int? previousAssignedToId,
        CancellationToken cancellationToken)
    {
        if (zadanie.AssignedToId is not int assigneeId || assigneeId == previousAssignedToId)
        {
            return;
        }

        try
        {
            await assignmentNotifier.NotifyAssignedAsync(zadanie.Id, assigneeId, cancellationToken);
        }
        catch (Exception ex)
        {
            // Persistence already succeeded — push is best-effort (clients also refresh on tab focus).
            logger.LogWarning(
                ex,
                "Failed to push TaskAssigned for zadanie {ZadanieId} to user {AssignedToId}.",
                zadanie.Id,
                assigneeId);
        }
    }

    private async Task ValidateGrzybobranieAsync(int? grzybobranieId, CancellationToken cancellationToken)
    {
        if (grzybobranieId is not { } id)
        {
            return;
        }


        if (await grzybobranieRepository.GetByIdAsync(id, cancellationToken) is null)
        {
            throw new ValidationFailedException($"Grzybobranie {id} does not exist.");
        }
    }

    private async Task ValidateAssignedToAsync(
        int? assignedToId,
        int? grzybobranieId,
        CancellationToken cancellationToken)
    {
        if (assignedToId is not { } id)
        {
            return;
        }

        if (await grzybiarzRepository.GetByIdAsync(id, cancellationToken) is null)
        {
            throw new ValidationFailedException($"Grzybiarz {id} does not exist.");
        }

        if (grzybobranieId is not int eventId)
        {
            return;
        }

        if (!await grzybobranieRepository.IsMemberAsync(eventId, id, cancellationToken))
        {
            throw new ValidationFailedException(
                $"Grzybiarz {id} is not a member of grzybobranie {eventId}.");
        }
    }

    private async Task ValidateCreatedByAsync(int? createdById, CancellationToken cancellationToken)
    {
        if (createdById is not { } id)
        {
            throw new ValidationFailedException("CreatedById is required.");
        }

        if (await grzybiarzRepository.GetByIdAsync(id, cancellationToken) is null)
        {
            throw new ValidationFailedException($"Grzybiarz {id} does not exist.");
        }
    }

    private static Zadanie Normalize(Zadanie source)
    {
        var nazwa = source.Nazwa.Trim();
        if (string.IsNullOrEmpty(nazwa))
        {
            throw new ValidationFailedException("Nazwa is required.");
        }

        var opis = source.Opis?.Trim();

        return new Zadanie
        {
            Id = source.Id,
            Nazwa = nazwa,
            Opis = string.IsNullOrEmpty(opis) ? null : opis,
            GrzybobranieId = source.GrzybobranieId,
            CreatedById = source.CreatedById,
            AssignedToId = source.AssignedToId,
            Status = source.Status,
        };
    }
}
