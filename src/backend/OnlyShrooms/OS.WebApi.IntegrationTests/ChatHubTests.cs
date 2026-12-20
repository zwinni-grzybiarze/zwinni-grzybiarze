using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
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
    public static void ClassInitialize(TestContext testContext)
    {
        _ = testContext;
        _factory = new ApiFactory();
        _ = _factory.Server;
    }

    [ClassCleanup]
    public static void ClassCleanup() => _factory.Dispose();

    [TestMethod]
    public async Task Negotiate_Anonymous_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync("/hubs/chat/negotiate?negotiateVersion=1", content: null);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Negotiate_WithAccessTokenQuery_ReturnsOk()
    {
        var (_, token) = await _factory.CreateConfirmedUserAsync();
        using var client = _factory.CreateClient();

        var response = await client.PostAsync(
            $"/hubs/chat/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(token)}",
            content: null);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task WebSocket_WithAccessTokenQuery_Connects()
    {
        var (_, token) = await _factory.CreateConfirmedUserAsync();
        using var client = _factory.CreateClient();
        var negotiate = await client.PostAsync(
            $"/hubs/chat/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(token)}",
            content: null);
        Assert.AreEqual(HttpStatusCode.OK, negotiate.StatusCode);

        await using var body = await negotiate.Content.ReadAsStreamAsync();
        using var json = await JsonDocument.ParseAsync(body);
        var connectionToken = json.RootElement.GetProperty("connectionToken").GetString();
        Assert.IsFalse(string.IsNullOrEmpty(connectionToken));

        var wsClient = _factory.Server.CreateWebSocketClient();
        var uri = new Uri(
            $"ws://localhost/hubs/chat?id={Uri.EscapeDataString(connectionToken)}&access_token={Uri.EscapeDataString(token)}");
        using var socket = await wsClient.ConnectAsync(uri, CancellationToken.None);

        Assert.AreEqual(WebSocketState.Open, socket.State);
        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
    }

    [TestMethod]
    public async Task JoinRoom_RoomIdTooLong_ThrowsHubException()
    {
        var hub = new ChatHub(new ThrowingChatService(), null!, null!);
        var tooLong = new string('x', ChatRooms.MaxRoomIdLength + 1);

        var ex = await Assert.ThrowsExactlyAsync<HubException>(() => hub.JoinRoom(tooLong));
        Assert.AreEqual("RoomId is too long.", ex.Message);
    }

    [TestMethod]
    public async Task JoinRoom_BlankRoomId_ThrowsHubException()
    {
        var hub = new ChatHub(new ThrowingChatService(), null!, null!);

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

    [TestMethod]
    public async Task RemoveMember_WithoutLeaveRoom_EvictsAllUserConnectionsFromBroadcasts()
    {
        var (organizerClient, organizer, _) = await _factory.CreateJwtClientAsync(imie: "Adam", nazwisko: "Organizator");
        using var _ = organizerClient;
        var (removedMember, removedToken) = await _factory.CreateConfirmedUserAsync(imie: "Wyrzucony", nazwisko: "Członek");
        var (remainingMember, remainingToken) = await _factory.CreateConfirmedUserAsync(imie: "Obecny", nazwisko: "Członek");
        var eventId = await CreateEventWithMembersAsync(organizer.Id, removedMember.Id, remainingMember.Id);
        var roomId = ChatRooms.ForGrzybobranie(eventId);

        await using var removedConnection1 = CreateHubConnection(removedToken);
        await using var removedConnection2 = CreateHubConnection(removedToken);
        await using var remainingConnection = CreateHubConnection(remainingToken);

        var receivedByRemoved1 = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var receivedByRemoved2 = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var receivedByRemaining = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        removedConnection1.On<ChatMessageResponse>("ReceiveMessage", msg => receivedByRemoved1.TrySetResult(msg));
        removedConnection2.On<ChatMessageResponse>("ReceiveMessage", msg => receivedByRemoved2.TrySetResult(msg));
        remainingConnection.On<ChatMessageResponse>("ReceiveMessage", msg => receivedByRemaining.TrySetResult(msg));

        await removedConnection1.StartAsync();
        await removedConnection2.StartAsync();
        await remainingConnection.StartAsync();
        await removedConnection1.InvokeAsync("JoinRoom", roomId);
        await removedConnection2.InvokeAsync("JoinRoom", roomId);
        await remainingConnection.InvokeAsync("JoinRoom", roomId);

        var deleteResponse = await organizerClient.DeleteAsync($"/api/grzybobrania/{eventId}/members/{removedMember.Id}");
        Assert.AreEqual(System.Net.HttpStatusCode.NoContent, deleteResponse.StatusCode);

        await remainingConnection.InvokeAsync("SendMessage", roomId, "Wiadomość po wyrzuceniu");

        var delivered = await receivedByRemaining.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual("Wiadomość po wyrzuceniu", delivered.Body);

        await Task.Delay(200);
        Assert.IsFalse(receivedByRemoved1.Task.IsCompleted);
        Assert.IsFalse(receivedByRemoved2.Task.IsCompleted);
    }

    [TestMethod]
    public async Task AdminWithoutMembership_CanJoinAndSendMessageInEventRoom()
    {
        var (member, memberToken) = await _factory.CreateConfirmedUserAsync(imie: "Adam", nazwisko: "Organizator");
        var (admin, adminToken) = await _factory.CreateConfirmedUserAsync(
            imie: "Anna",
            nazwisko: "Admin",
            rola: RolaUzytkownika.Admin);
        var eventId = await CreateEventWithMembersAsync(member.Id);
        var roomId = ChatRooms.ForGrzybobranie(eventId);

        await using var memberConnection = CreateHubConnection(memberToken);
        await using var adminConnection = CreateHubConnection(adminToken);

        var received = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        memberConnection.On<ChatMessageResponse>("ReceiveMessage", msg => received.TrySetResult(msg));

        await memberConnection.StartAsync();
        await adminConnection.StartAsync();
        await memberConnection.InvokeAsync("JoinRoom", roomId);
        await adminConnection.InvokeAsync("JoinRoom", roomId);

        await adminConnection.InvokeAsync("SendMessage", roomId, "Wiadomość administratora");

        var broadcast = await received.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(roomId, broadcast.RoomId);
        Assert.AreEqual(admin.Id.ToString(), broadcast.SenderId);
        Assert.AreEqual("Wiadomość administratora", broadcast.Body);
    }

    [TestMethod]
    public async Task DemoteAdminToUser_EvictsNonMemberRooms_KeepsMemberAndGlobalRooms()
    {
        var (actingAdminClient, _, _) = await _factory.CreateJwtClientAsync(
            imie: "Super",
            nazwisko: "Admin",
            rola: RolaUzytkownika.Admin);
        using var _ = actingAdminClient;
        var (_, targetAdmin, targetToken) = await _factory.CreateJwtClientAsync(
            imie: "Degradowany",
            nazwisko: "Admin",
            rola: RolaUzytkownika.Admin);
        var (member, memberToken) = await _factory.CreateConfirmedUserAsync(imie: "Adam", nazwisko: "Członek");

        var nonMemberEventId = await CreateEventWithMembersAsync(member.Id);
        var memberEventId = await CreateEventWithMembersAsync(member.Id, targetAdmin.Id);
        var nonMemberRoom = ChatRooms.ForGrzybobranie(nonMemberEventId);
        var memberRoom = ChatRooms.ForGrzybobranie(memberEventId);

        await using var targetConnection = CreateHubConnection(targetToken);
        await using var memberConnection = CreateHubConnection(memberToken);

        var nonMemberBody = $"Tylko dla uczestników {Guid.NewGuid():N}";
        var memberBody = $"Dla członków wyprawy {Guid.NewGuid():N}";
        var globalBody = $"Wiadomość globalna {Guid.NewGuid():N}";

        var receivedNonMember = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var receivedMember = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var receivedGlobal = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        targetConnection.On<ChatMessageResponse>("ReceiveMessage", msg =>
        {
            if (msg.RoomId == nonMemberRoom && msg.Body == nonMemberBody)
                receivedNonMember.TrySetResult(msg);
            else if (msg.RoomId == memberRoom && msg.Body == memberBody)
                receivedMember.TrySetResult(msg);
            else if (msg.RoomId == ChatRooms.Global && msg.Body == globalBody)
                receivedGlobal.TrySetResult(msg);
        });

        await targetConnection.StartAsync();
        await memberConnection.StartAsync();
        await targetConnection.InvokeAsync("JoinRoom", nonMemberRoom);
        await targetConnection.InvokeAsync("JoinRoom", memberRoom);
        await targetConnection.InvokeAsync("JoinRoom", ChatRooms.Global);

        var response = await actingAdminClient.PutAsJsonAsync(
            $"/api/grzybiarze/{targetAdmin.Id}/role",
            new UpdateGrzybiarzRoleRequest { Rola = RolaUzytkownikaDto.Uzytkownik });
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        await memberConnection.InvokeAsync("SendMessage", nonMemberRoom, nonMemberBody);
        await memberConnection.InvokeAsync("SendMessage", memberRoom, memberBody);
        await memberConnection.InvokeAsync("SendMessage", ChatRooms.Global, globalBody);

        var memberMsg = await receivedMember.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var globalMsg = await receivedGlobal.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(memberBody, memberMsg.Body);
        Assert.AreEqual(globalBody, globalMsg.Body);

        await Task.Delay(200);
        Assert.IsFalse(receivedNonMember.Task.IsCompleted);
    }

    [TestMethod]
    public async Task DeleteUser_EvictsAllUserConnectionsFromAllRooms()
    {
        var (actingAdminClient, _, _) = await _factory.CreateJwtClientAsync(
            imie: "Super",
            nazwisko: "Admin",
            rola: RolaUzytkownika.Admin);
        using var _ = actingAdminClient;
        var (_, deletedUser, deletedToken) = await _factory.CreateJwtClientAsync(
            imie: "Usuwany",
            nazwisko: "Grzybiarz");
        var (otherMember, otherToken) = await _factory.CreateConfirmedUserAsync(imie: "Obecny", nazwisko: "Członek");

        var eventId = await CreateEventWithMembersAsync(otherMember.Id, deletedUser.Id);
        var eventRoom = ChatRooms.ForGrzybobranie(eventId);
        var eventBody = $"Po usunięciu w pokoju {Guid.NewGuid():N}";
        var globalBody = $"Po usunięciu globalnie {Guid.NewGuid():N}";

        await using var deletedConnection = CreateHubConnection(deletedToken);
        await using var otherConnection = CreateHubConnection(otherToken);

        var receivedEvent = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var receivedGlobal = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var otherReceivedEvent = new TaskCompletionSource<ChatMessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        deletedConnection.On<ChatMessageResponse>("ReceiveMessage", msg =>
        {
            if (msg.RoomId == eventRoom && msg.Body == eventBody)
                receivedEvent.TrySetResult(msg);
            else if (msg.RoomId == ChatRooms.Global && msg.Body == globalBody)
                receivedGlobal.TrySetResult(msg);
        });
        otherConnection.On<ChatMessageResponse>("ReceiveMessage", msg =>
        {
            if (msg.RoomId == eventRoom && msg.Body == eventBody)
                otherReceivedEvent.TrySetResult(msg);
        });

        await deletedConnection.StartAsync();
        await otherConnection.StartAsync();
        await deletedConnection.InvokeAsync("JoinRoom", eventRoom);
        await deletedConnection.InvokeAsync("JoinRoom", ChatRooms.Global);
        await otherConnection.InvokeAsync("JoinRoom", eventRoom);

        var deleteResponse = await actingAdminClient.DeleteAsync($"/api/grzybiarze/{deletedUser.Id}");
        Assert.AreEqual(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        await otherConnection.InvokeAsync("SendMessage", eventRoom, eventBody);
        await otherConnection.InvokeAsync("SendMessage", ChatRooms.Global, globalBody);

        var delivered = await otherReceivedEvent.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(eventBody, delivered.Body);

        await Task.Delay(200);
        Assert.IsFalse(receivedEvent.Task.IsCompleted);
        Assert.IsFalse(receivedGlobal.Task.IsCompleted);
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
