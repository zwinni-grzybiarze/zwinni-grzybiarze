using OS.Model;

namespace OS.Interfaces.Services;

public interface IChatService
{
    Task<ChatMessage> SendAsync(string roomId, string body, UserContext user, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ChatMessage>> GetHistoryAsync(string roomId, UserContext user, DateTime? before = null, Guid? beforeId = null, int limit = ChatRooms.DefaultHistoryLimit, CancellationToken cancellationToken = default);
}
