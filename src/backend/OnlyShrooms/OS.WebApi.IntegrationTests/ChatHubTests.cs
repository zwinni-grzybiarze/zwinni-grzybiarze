using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using OS.Interfaces.Repositories;
using OS.Interfaces.Services;
using OS.Model;
using OS.WebApi.Hubs;
using OS.WebApiDto;

namespace OS.WebApi.IntegrationTests;

[TestClass]
public sealed class ChatHubTests
{
    private static ApiFactory _factory = null!;

    [ClassInitialize]
    public static void ClassInitialize(TestContext _) => _factory = new ApiFactory();

    [ClassCleanup]
    public static void ClassCleanup() => _factory.Dispose();

    [TestMethod]
    public async Task JoinRoom_RoomIdTooLong_ThrowsHubException()
    {
        var hub = new ChatHub(new ThrowingChatService(), null!);
        var tooLong = new string('x', ChatRooms.MaxRoomIdLength + 1);

        var ex = await Assert.ThrowsExactlyAsync<HubException>(() => hub.JoinRoom(tooLong));
        Assert.AreEqual("RoomId is too long.", ex.Message);
    }

    [TestMethod]
    public async Task JoinRoom_BlankRoomId_ThrowsHubException()
    {
        var hub = new ChatHub(new ThrowingChatService(), null!);

        var ex = await Assert.ThrowsExactlyAsync<HubException>(() => hub.JoinRoom("   "));
        Assert.AreEqual("RoomId is required.", ex.Message);
    }

    [TestMethod]
    public async Task JoinRoom_EventMember_Succeeds()
    {
        var (member, token) = await _factory.CreateConfirmedUserAsync(imie: "Jan", nazwisko: "Członek");
        var eventId = await CreateEventWithMembersAsync(member.Id);
        var roomId = $"grzybobranie:{eventId}";

        await using var connection = CreateHubConnection(token);
        await connection.StartAsync();

        await connection.InvokeAsync("JoinRoom", roomId);
    }

    [TestMethod]
    public async Task JoinRoom_NonMember_ThrowsHubException()
    {
        var (owner, _) = await _factory.CreateConfirmedUserAsync(imie: "Adam", nazwisko: "Organizator");
        var (_, nonMemberToken) = await _factory.CreateConfirmedUserAsync(imie: "Obcy", nazwisko: "Użytkownik");
        var eventId = await CreateEventWithMembersAsync(owner.Id);
        var roomId = $"grzybobranie:{eventId}";

        await using var connection = CreateHubConnection(nonMemberToken);
        await connection.StartAsync();

        var ex = await Assert.ThrowsExactlyAsync<HubException>(() => connection.InvokeAsync("JoinRoom", roomId));
        StringAssert.Contains(ex.Message, "Nie masz dostępu do tego pokoju czatu.");
    }

    [TestMethod]
    public async Task SendMessage_EventMember_PersistsAndBroadcastsToRoomMembers()
    {
        var (sender, senderToken) = await _factory.CreateConfirmedUserAsync(imie: "Kasia", nazwisko: "Nadawca");
        var (listener, listenerToken) = await _factory.CreateConfirmedUserAsync(imie: "Piotr", nazwisko: "Odbiorca");
        var eventId = await CreateEventWithMembersAsync(sender.Id, listener.Id);
        var roomId = $"grzybobranie:{eventId}";

        await using var senderConnection = CreateHubConnection(senderToken);
        await using var listenerConnection = CreateHubConnection(listenerToken);

        var received = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        listenerConnection.On<ChatMessageResponse>("ReceiveMessage", msg => received.TrySetResult(msg));

        await senderConnection.StartAsync();
        await listenerConnection.StartAsync();
        await senderConnection.InvokeAsync("JoinRoom", roomId);
        await listenerConnection.InvokeAsync("JoinRoom", roomId);

        await senderConnection.InvokeAsync("SendMessage", roomId, "Cześć z lasu");

        var broadcast = await received.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(roomId, broadcast.RoomId);
        Assert.AreEqual(sender.Id.ToString(), broadcast.SenderId);
        Assert.AreEqual("Kasia Nadawca", broadcast.SenderName);
        Assert.AreEqual("Cześć z lasu", broadcast.Body);

        await using var scope = _factory.Services.CreateAsyncScope();
        var chatService = scope.ServiceProvider.GetRequiredService<IChatService>();
        var history = await chatService.GetHistoryAsync(roomId, new UserContext(sender.Id, sender.Rola));
        Assert.IsTrue(history.Any(m => m.Id == broadcast.Id && m.Body == "Cześć z lasu"));
    }

    [TestMethod]
    public async Task SendMessage_NonMember_ThrowsHubException()
    {
        var (owner, _) = await _factory.CreateConfirmedUserAsync(imie: "Adam", nazwisko: "Organizator");
        var (_, nonMemberToken) = await _factory.CreateConfirmedUserAsync(imie: "Obcy", nazwisko: "Intruz");
        var eventId = await CreateEventWithMembersAsync(owner.Id);
        var roomId = $"grzybobranie:{eventId}";

        await using var connection = CreateHubConnection(nonMemberToken);
        await connection.StartAsync();

        var ex = await Assert.ThrowsExactlyAsync<HubException>(
            () => connection.InvokeAsync("SendMessage", roomId, "Niepowołana wiadomość"));
        StringAssert.Contains(ex.Message, "Nie masz dostępu do tego pokoju czatu.");
    }

    [TestMethod]
    public async Task LeaveRoom_RemovedMember_SucceedsAndStopsReceivingBroadcasts()
    {
        var (removedMember, removedToken) = await _factory.CreateConfirmedUserAsync(imie: "Były", nazwisko: "Członek");
        var (remainingMember, remainingToken) = await _factory.CreateConfirmedUserAsync(imie: "Obecny", nazwisko: "Członek");
        var eventId = await CreateEventWithMembersAsync(removedMember.Id, remainingMember.Id);
        var roomId = $"grzybobranie:{eventId}";

        await using var removedConnection = CreateHubConnection(removedToken);
        await using var remainingConnection = CreateHubConnection(remainingToken);

        var receivedByRemoved = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var receivedByRemaining = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        removedConnection.On<ChatMessageResponse>("ReceiveMessage", msg => receivedByRemoved.TrySetResult(msg));
        remainingConnection.On<ChatMessageResponse>("ReceiveMessage", msg => receivedByRemaining.TrySetResult(msg));

        await removedConnection.StartAsync();
        await remainingConnection.StartAsync();
        await removedConnection.InvokeAsync("JoinRoom", roomId);
        await remainingConnection.InvokeAsync("JoinRoom", roomId);

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var events = scope.ServiceProvider.GetRequiredService<IGrzybobranieRepository>();
            Assert.IsTrue(await events.RemoveMemberAsync(eventId, removedMember.Id));
        }

        await removedConnection.InvokeAsync("LeaveRoom", roomId);

        await remainingConnection.InvokeAsync("SendMessage", roomId, "Wiadomość po wyjściu");

        var delivered = await receivedByRemaining.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual("Wiadomość po wyjściu", delivered.Body);

        await Task.Delay(200);
        Assert.IsFalse(receivedByRemoved.Task.IsCompleted);
    }

    private static HubConnection CreateHubConnection(string jwt) =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(_factory.Server.BaseAddress, "/hubs/chat"), options =>
            {
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                options.AccessTokenProvider = () => Task.FromResult<string?>(jwt);
            })
            .Build();

    private static async Task<int> CreateEventWithMembersAsync(params int[] memberIds)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var events = scope.ServiceProvider.GetRequiredService<IGrzybobranieRepository>();
        var created = await events.AddAsync(new Grzybobranie
        {
            Nazwa = $"Wyprawa-{Guid.NewGuid():N}",
            Lokalizacja = "Las",
            DataOd = DateTime.UtcNow,
            DataDo = DateTime.UtcNow.AddHours(2),
        });

        for (var i = 0; i < memberIds.Length; i++)
        {
            var role = i == 0 ? RolaWGrzybobraniu.Organizator : RolaWGrzybobraniu.Grzybiarz;
            await events.AddMemberAsync(created.Id, memberIds[i], role);
        }

        return created.Id;
    }

    private sealed class ThrowingChatService : IChatService
    {
        public Task<ChatMessage> SendAsync(
            string roomId,
            string body,
            UserContext user,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<ChatMessage>> GetHistoryAsync(
            string roomId,
            UserContext user,
            DateTime? before = null,
            Guid? beforeId = null,
            int limit = ChatRooms.DefaultHistoryLimit,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
