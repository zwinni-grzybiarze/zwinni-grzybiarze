using OS.Interfaces.Events;
using OS.Interfaces.Repositories;
using OS.Model;
using OS.Model.Events;

namespace OS.WebApi.Hubs;

internal sealed class ChatRoomAccessRevocationHandler(
    ChatRoomConnectionManager connectionManager,
    IGrzybobranieRepository grzybobranieRepository)
    : IDomainEventHandler<GrzybobranieMemberRemovedEvent>,
        IDomainEventHandler<GrzybiarzDeletedEvent>,
        IDomainEventHandler<GrzybiarzDemotedFromAdminEvent>
{
    public Task HandleAsync(GrzybobranieMemberRemovedEvent e, CancellationToken ct = default)
        => connectionManager.RevokeRoomAccessAsync(ChatRooms.ForGrzybobranie(e.GrzybobranieId), e.UserId, ct);

    public Task HandleAsync(GrzybiarzDeletedEvent e, CancellationToken ct = default)
        => connectionManager.RevokeAllRoomsAsync(e.UserId, ct);

    public async Task HandleAsync(GrzybiarzDemotedFromAdminEvent e, CancellationToken ct = default)
    {
        var memberForays = await grzybobranieRepository.GetAllAsync(
            new UserContext(e.UserId, RolaUzytkownika.Uzytkownik), ct);
        var allowedRooms = memberForays
            .Select(f => ChatRooms.ForGrzybobranie(f.Id))
            .Append(ChatRooms.Global)
            .ToHashSet(StringComparer.Ordinal);

        await connectionManager.RevokeRoomsExceptAsync(e.UserId, allowedRooms, ct);
    }
}
