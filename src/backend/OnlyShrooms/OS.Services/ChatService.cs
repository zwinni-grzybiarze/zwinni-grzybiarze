using OS.Interfaces.Repositories;
using OS.Interfaces.Services;
using OS.Model;

namespace OS.Services;

internal sealed class ChatService(
    IChatMessageRepository repository,
    IGrzybobranieRepository grzybobranieRepository,
    IGrzybiarzRepository grzybiarzRepository) : IChatService
{
    public async Task<ChatMessage> SendAsync(
        string roomId,
        string body,
        UserContext user,
        CancellationToken cancellationToken = default)
    {
        var normalizedRoomId = ChatRooms.NormalizeRoomId(roomId);
        var normalizedBody = NormalizeBody(body);
        var sender = await grzybiarzRepository.GetByIdAsync(user.UserId, cancellationToken)
            ?? throw new ForbiddenException("A registered user profile is required to chat.");
        await EnsureRoomAccessAsync(normalizedRoomId, user, cancellationToken);

        var message = new ChatMessage
        {
            Id = Guid.NewGuid(),
            RoomId = normalizedRoomId,
            SenderId = sender.Id.ToString(),
            SenderName = $"{sender.Imie} {sender.Nazwisko}".Trim(),
            Body = normalizedBody,
            SentAt = DateTime.UtcNow,
        };

        return await repository.AddAsync(message, cancellationToken);
    }

    public async Task<IReadOnlyList<ChatMessage>> GetHistoryAsync(
        string roomId,
        UserContext user,
        DateTime? before = null,
        Guid? beforeId = null,
        int limit = ChatRooms.DefaultHistoryLimit,
        CancellationToken cancellationToken = default)
    {
        var normalizedRoomId = ChatRooms.NormalizeRoomId(roomId);
        var clampedLimit = Math.Clamp(limit, 1, ChatRooms.MaxHistoryLimit);
        var cursor = ChatRooms.NormalizeUtc(before);
        await EnsureRoomAccessAsync(normalizedRoomId, user, cancellationToken);
        return await repository.GetHistoryAsync(
            normalizedRoomId,
            cursor,
            beforeId,
            clampedLimit,
            cancellationToken);
    }

    private async Task EnsureRoomAccessAsync(string roomId, UserContext user, CancellationToken cancellationToken)
    {
        if (roomId == ChatRooms.Global)
            return;
        if (!ChatRooms.TryGetGrzybobranieId(roomId, out var eventId)
            || !await grzybobranieRepository.IsMemberAsync(eventId, user.UserId, cancellationToken))
            throw new ForbiddenException("Nie masz dostępu do tego pokoju czatu.");
    }

    private static string NormalizeBody(string? body)
    {
        var trimmed = body?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new ValidationFailedException("Body is required.");
        }

        if (trimmed.Length > ChatRooms.MaxBodyLength)
        {
            throw new ValidationFailedException($"Body must be at most {ChatRooms.MaxBodyLength} characters.");
        }

        return trimmed;
    }
}
