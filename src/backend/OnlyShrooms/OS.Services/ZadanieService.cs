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
    public Task<IReadOnlyList<Zadanie>> GetAllAsync(CancellationToken cancellationToken = default)
        => repository.GetAllAsync(cancellationToken);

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
        await ValidateAssignedToAsync(normalized.AssignedToId, cancellationToken);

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
        if (existing.CreatedById is int createdById
            && createdById != authorizedCreatedById)
        {
            throw new ForbiddenException("You are not allowed to edit this task.");
        }

        var previousAssignedToId = existing.AssignedToId;
        var normalized = Normalize(zadanie);
        normalized.Id = id;

        if (normalized.Status == ZadanieStatus.Zarchiwizowane)
        {
            normalized.GrzybobranieId = null;
            updateGrzybobranieId = true;
        }

        if (updateGrzybobranieId)
        {
            await ValidateGrzybobranieAsync(normalized.GrzybobranieId, cancellationToken);
        }

        await ValidateAssignedToAsync(normalized.AssignedToId, cancellationToken);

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
        if (grzybobranieId is not int id)
        {
            return;
        }

        if (await grzybobranieRepository.GetByIdAsync(id, cancellationToken) is null)
        {
            throw new ValidationFailedException($"Grzybobranie {id} does not exist.");
        }
    }

    private async Task ValidateAssignedToAsync(int? assignedToId, CancellationToken cancellationToken)
    {
        if (assignedToId is not int id)
        {
            return;
        }

        if (await grzybiarzRepository.GetByIdAsync(id, cancellationToken) is null)
        {
            throw new ValidationFailedException($"Grzybiarz {id} does not exist.");
        }
    }

    private async Task ValidateCreatedByAsync(int? createdById, CancellationToken cancellationToken)
    {
        if (createdById is not int id)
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
        var nazwa = source.Nazwa?.Trim();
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
