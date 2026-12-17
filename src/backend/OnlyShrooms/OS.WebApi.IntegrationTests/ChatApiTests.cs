using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OS.Interfaces.Services;
using OS.Model;
using OS.Interfaces.Repositories;

namespace OS.WebApi.IntegrationTests;

[TestClass]
public sealed class ChatApiTests
{
    private static ApiFactory _factory = null!;
    private HttpClient _client = null!;
    private UserContext _caller = null!;

    [ClassInitialize]
    public static void ClassInitialize(TestContext _) => _factory = new ApiFactory();

    [ClassCleanup]
    public static void ClassCleanup() => _factory.Dispose();

    [TestInitialize]
    public async Task Initialize()
    {
        var (client, user, _) = await _factory.CreateJwtClientAsync();
        _client = client;
        _caller = new UserContext(user.Id, user.Rola);
    }

    [TestCleanup]
    public void Cleanup() => _client.Dispose();

    [TestMethod]
    public async Task GetHistory_ReturnsPersistedGlobalMessagesInAscendingOrder()
    {
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var chat = scope.ServiceProvider.GetRequiredService<IChatService>();
            await chat.SendAsync(ChatRooms.Global, "pierwsza", _caller);
            await chat.SendAsync(ChatRooms.Global, "druga", _caller);
        }

        var response = await _client.GetAsync($"/api/chat/rooms/{ChatRooms.Global}/messages?limit=50");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(JsonValueKind.Array, body.ValueKind);

        var globalMessages = body.EnumerateArray()
            .Where(m => m.GetProperty("roomId").GetString() == ChatRooms.Global)
            .ToList();

        Assert.IsGreaterThanOrEqualTo(2, globalMessages.Count);
        Assert.AreEqual("pierwsza", globalMessages[^2].GetProperty("body").GetString());
        Assert.AreEqual("druga", globalMessages[^1].GetProperty("body").GetString());
        Assert.IsFalse(globalMessages.Any(m => m.GetProperty("body").GetString() == "ukryta"));

        var last = globalMessages[^1];
        Assert.IsFalse(string.IsNullOrWhiteSpace(last.GetProperty("chatMessageId").GetString()));
        Assert.AreEqual(_caller.UserId.ToString(), last.GetProperty("senderId").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(last.GetProperty("senderName").GetString()));
    }

    [TestMethod]
    public async Task GetHistory_UnknownRoom_ReturnsForbidden()
    {
        var response = await _client.GetAsync("/api/chat/rooms/empty-room-xyz/messages");

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task GetHistory_BeforeAndBeforeId_ReturnsOlderPage()
    {
        var roomId = "grzybobranie:1";
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var events = scope.ServiceProvider.GetRequiredService<IGrzybobranieRepository>();
            var created = await events.AddAsync(new Grzybobranie { Nazwa = "Chat", Lokalizacja = "Las", DataOd = DateTime.UtcNow, DataDo = DateTime.UtcNow.AddHours(1) });
            roomId = $"grzybobranie:{created.Id}";
            await events.AddMemberAsync(created.Id, _caller.UserId, RolaWGrzybobraniu.Grzybiarz);
        }
        ChatMessage first;
        ChatMessage second;

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var chat = scope.ServiceProvider.GetRequiredService<IChatService>();
            first = await chat.SendAsync(roomId, "first-msg", _caller);
            second = await chat.SendAsync(roomId, "second-msg", _caller);
        }

        // Cursor = newest edge of a limit-1 page (SentAt DESC, Id DESC).
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var chat = scope.ServiceProvider.GetRequiredService<IChatService>();
            var newestPage = await chat.GetHistoryAsync(roomId, _caller, limit: 1);
            Assert.HasCount(1, newestPage);
            var cursor = newestPage[0];
            var otherId = cursor.Id == first.Id ? second.Id : first.Id;

            var before = Uri.EscapeDataString(cursor.SentAt.ToUniversalTime().ToString("o"));
            var response = await _client.GetAsync(
                $"/api/chat/rooms/{roomId}/messages?before={before}&beforeId={cursor.Id}&limit=50");

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var ids = body.EnumerateArray()
                .Select(m => m.GetProperty("chatMessageId").GetString())
                .ToHashSet();

            Assert.Contains(otherId.ToString(), ids);
            Assert.DoesNotContain(cursor.Id.ToString(), ids);
        }
    }

    [TestMethod]
    public async Task GetHistory_AdminWithoutMembership_ReturnsOk()
    {
        int eventId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var events = scope.ServiceProvider.GetRequiredService<IGrzybobranieRepository>();
            var created = await events.AddAsync(new Grzybobranie
            {
                Nazwa = "AdminChat",
                Lokalizacja = "Las",
                DataOd = DateTime.UtcNow,
                DataDo = DateTime.UtcNow.AddHours(1),
            });
            eventId = created.Id;
        }

        var (adminClient, _, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        using var _ = adminClient;

        var response = await adminClient.GetAsync($"/api/chat/rooms/{ChatRooms.ForGrzybobranie(eventId)}/messages");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task GetHistory_AdminUnknownOrMissingRoom_ReturnsForbidden()
    {
        var (adminClient, _, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        using var _ = adminClient;

        var unknownResponse = await adminClient.GetAsync("/api/chat/rooms/empty-room-xyz/messages");
        var missingEventResponse = await adminClient.GetAsync("/api/chat/rooms/grzybobranie:999999/messages");

        Assert.AreEqual(HttpStatusCode.Forbidden, unknownResponse.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, missingEventResponse.StatusCode);
    }
}
