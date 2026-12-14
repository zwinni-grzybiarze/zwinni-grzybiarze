using OS.Interfaces.Events;
using OS.Interfaces.Repositories;
using OS.Interfaces.Services;
using OS.Model;
using OS.Model.Events;

namespace OS.Services;

internal sealed class GrzybobranieService(
    IGrzybobranieRepository repository,
    IDomainEventPublisher eventPublisher,
    IGrzybiarzRepository? grzybiarzRepository = null) : IGrzybobranieService
{
    public Task<IReadOnlyList<Grzybobranie>> GetAllAsync(UserContext user, CancellationToken cancellationToken = default)
        => repository.GetAllAsync(user, cancellationToken);

    public Task<Grzybobranie?> GetByIdAsync(int id, UserContext user, CancellationToken cancellationToken = default)
        => repository.GetByIdAsync(id, user, cancellationToken);

    public async Task<Grzybobranie> CreateAsync(Grzybobranie grzybobranie, UserContext user, CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(grzybobranie);
        normalized.Id = 0;
        normalized.CreatedById = user.UserId;
        var created = await repository.AddAsync(normalized, cancellationToken);
        await repository.AddMemberAsync(created.Id, user.UserId, RolaWGrzybobraniu.Organizator, cancellationToken);
        return created;
    }

    public async Task<Grzybobranie?> UpdateAsync(int id, Grzybobranie grzybobranie, UserContext user, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
            return null;
        if (!await CanManageEventAsync(id, user, cancellationToken))
            throw new ForbiddenException("Nie masz uprawnień do edycji tego grzybobrania.");
        var normalized = Normalize(grzybobranie);
        normalized.Id = id;
        normalized.CreatedById = existing.CreatedById;
        return await repository.UpdateAsync(normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<GrzybobranieMember>> GetMembersAsync(int grzybobranieId, UserContext user, CancellationToken cancellationToken = default)
    {
        if (await repository.GetByIdAsync(grzybobranieId, user, cancellationToken) is null)
            throw new ForbiddenException("Nie masz dostępu do tego grzybobrania.");
        return await repository.GetMembersAsync(grzybobranieId, cancellationToken);
    }

    public async Task<GrzybobranieMember> AddMemberAsync(int grzybobranieId, int grzybiarzId, RolaWGrzybobraniu role, UserContext user, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(role))
            throw new ValidationFailedException("Nieprawidłowa rola w grzybobraniu.");
        if (await repository.GetByIdAsync(grzybobranieId, cancellationToken) is null)
            throw new ValidationFailedException($"Grzybobranie {grzybobranieId} nie istnieje.");
        if (!await CanManageEventAsync(grzybobranieId, user, cancellationToken))
            throw new ForbiddenException("Tylko organizator może dodawać uczestników.");
        if (grzybiarzRepository is not null
            && await grzybiarzRepository.GetByIdAsync(grzybiarzId, cancellationToken) is null)
            throw new ValidationFailedException($"Grzybiarz {grzybiarzId} nie istnieje.");
        if (await repository.IsMemberAsync(grzybobranieId, grzybiarzId, cancellationToken))
            throw new ValidationFailedException("Użytkownik jest już uczestnikiem tego grzybobrania.");
        return await repository.AddMemberAsync(grzybobranieId, grzybiarzId, role, cancellationToken);
    }

    public async Task<bool> UpdateMemberRoleAsync(int grzybobranieId, int grzybiarzId, RolaWGrzybobraniu role, UserContext user, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(role))
            throw new ValidationFailedException("Nieprawidłowa rola w grzybobraniu.");
        if (!await CanManageEventAsync(grzybobranieId, user, cancellationToken))
            throw new ForbiddenException("Tylko organizator może zmieniać role.");
        var result = await repository.UpdateMemberRoleIfNotLastOrganizerAsync(grzybobranieId, grzybiarzId, role, cancellationToken);
        return EnsureNotLastOrganizer(result);
    }

    public async Task<bool> RemoveMemberAsync(int grzybobranieId, int grzybiarzId, UserContext user, CancellationToken cancellationToken = default)
    {
        var isSelfRemoval = user.UserId == grzybiarzId;
        if (!isSelfRemoval && !await CanManageEventAsync(grzybobranieId, user, cancellationToken))
            throw new ForbiddenException("Tylko organizator może usuwać uczestników.");

        var result = await repository.RemoveMemberIfNotLastOrganizerAsync(grzybobranieId, grzybiarzId, cancellationToken);
        var removed = EnsureNotLastOrganizer(result);

        if (removed)
        {
            await eventPublisher.PublishAsync(new GrzybobranieMemberRemovedEvent(grzybobranieId, grzybiarzId),
                CancellationToken.None);
        }

        return removed;
    }

    private static bool EnsureNotLastOrganizer(MemberMutationResult result)
    {
        if (result == MemberMutationResult.LastOrganizer)
            throw new ForbiddenException("Grzybobranie musi mieć co najmniej jednego organizatora.");
        return result == MemberMutationResult.Success;
    }

    private async Task<bool> CanManageEventAsync(int grzybobranieId, UserContext user, CancellationToken cancellationToken)
    {
        if (user.Rola == RolaUzytkownika.Admin)
            return true;
        return await repository.IsOrganizerAsync(grzybobranieId, user.UserId, cancellationToken);
    }

    private static Grzybobranie Normalize(Grzybobranie source)
    {
        var nazwa = source.Nazwa?.Trim();
        if (string.IsNullOrEmpty(nazwa))
        {
            throw new ValidationFailedException("Nazwa is required.");
        }

        var lokalizacja = source.Lokalizacja?.Trim();
        if (string.IsNullOrEmpty(lokalizacja))
        {
            throw new ValidationFailedException("Lokalizacja is required.");
        }

        if (source.DataDo < source.DataOd)
        {
            throw new ValidationFailedException("DataDo must not be earlier than DataOd.");
        }

        var opis = source.Opis?.Trim();

        return new Grzybobranie
        {
            Id = source.Id,
            Nazwa = nazwa,
            Opis = string.IsNullOrEmpty(opis) ? null : opis,
            Lokalizacja = lokalizacja,
            DataOd = source.DataOd,
            DataDo = source.DataDo,
            Status = source.Status,
        };
    }
}
