using OS.Model;

namespace OS.Services.Tests;

[TestClass]
public sealed class ChatServiceTests
{
    private FakeChatMessageRepository _repository = null!;
    private FakeGrzybobranieRepository _events = null!;
    private FakeGrzybiarzRepository _users = null!;
    private ChatService _service = null!;
    private readonly UserContext _caller = new(1, RolaUzytkownika.Uzytkownik);

    [TestInitialize]
    public void Initialize()
    {
        _repository = new FakeChatMessageRepository();
        _events = new FakeGrzybobranieRepository();
        _users = new FakeGrzybiarzRepository();
        _users.AddAsync(new Grzybiarz { Id = 1, Email = "chat@example.com", Imie = "Jan", Nazwisko = "Kowalski", EmailConfirmed = true }).GetAwaiter().GetResult();
        _service = new ChatService(_repository, _events, _users);
    }

    [TestMethod]
    public async Task SendAsync_PersistsTrimmedMessageWithUtcTimestamp()
    {
        var message = await _service.SendAsync(
            "  global  ",
            "  cześć  ",
            _caller);

        Assert.AreEqual(ChatRooms.Global, message.RoomId);
        Assert.AreEqual("1", message.SenderId);
        Assert.AreEqual("Jan Kowalski", message.SenderName);
        Assert.AreEqual("cześć", message.Body);
        Assert.AreNotEqual(Guid.Empty, message.Id);
        Assert.AreEqual(DateTimeKind.Utc, message.SentAt.Kind);
    }

    [TestMethod]
    public async Task SendAsync_EmptyBody_Throws()
    {
        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() =>
            _service.SendAsync(ChatRooms.Global, "   ", _caller));
    }

    [TestMethod]
    public async Task SendAsync_RoomIdTooLong_Throws()
    {
        var tooLong = new string('x', ChatRooms.MaxRoomIdLength + 1);
        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() =>
            _service.SendAsync(tooLong, "hej", _caller));
    }

    [TestMethod]
    public void NormalizeRoomId_SharedRules_TrimAndLength()
    {
        Assert.AreEqual("global", ChatRooms.NormalizeRoomId("  global  "));
        Assert.ThrowsExactly<ValidationFailedException>(() => ChatRooms.NormalizeRoomId(" "));
        Assert.ThrowsExactly<ValidationFailedException>(() =>
            ChatRooms.NormalizeRoomId(new string('a', ChatRooms.MaxRoomIdLength + 1)));
    }

    [TestMethod]
    public async Task GetHistoryAsync_FiltersByRoomAndRespectsLimit()
    {
        var t1 = new DateTime(2026, 11, 12, 10, 0, 0, DateTimeKind.Utc);
        var t2 = new DateTime(2026, 11, 12, 10, 1, 0, DateTimeKind.Utc);
        var t3 = new DateTime(2026, 11, 12, 10, 2, 0, DateTimeKind.Utc);

        await _repository.AddAsync(new ChatMessage
        {
            Id = Guid.NewGuid(),
            RoomId = ChatRooms.Global,
            SenderId = "u1",
            SenderName = "A",
            Body = "one",
            SentAt = t1,
        });
        await _repository.AddAsync(new ChatMessage
        {
            Id = Guid.NewGuid(),
            RoomId = "other",
            SenderId = "u1",
            SenderName = "A",
            Body = "hidden",
            SentAt = t2,
        });
        await _repository.AddAsync(new ChatMessage
        {
            Id = Guid.NewGuid(),
            RoomId = ChatRooms.Global,
            SenderId = "u2",
            SenderName = "B",
            Body = "two",
            SentAt = t2,
        });
        await _repository.AddAsync(new ChatMessage
        {
            Id = Guid.NewGuid(),
            RoomId = ChatRooms.Global,
            SenderId = "u3",
            SenderName = "C",
            Body = "three",
            SentAt = t3,
        });

        var history = await _service.GetHistoryAsync(ChatRooms.Global, _caller, limit: 2);

        Assert.HasCount(2, history);
        Assert.AreEqual("two", history[0].Body);
        Assert.AreEqual("three", history[1].Body);
        Assert.IsTrue(history.All(m => m.RoomId == ChatRooms.Global));
    }

    [TestMethod]
    public async Task GetHistoryAsync_WhitespaceRoomId_MatchesTrimmedPersistedRoom()
    {
        await _service.SendAsync("  global  ", "hej", _caller);

        var history = await _service.GetHistoryAsync(" global", _caller, limit: 10);

        Assert.HasCount(1, history);
        Assert.AreEqual(ChatRooms.Global, history[0].RoomId);
        Assert.AreEqual("hej", history[0].Body);
    }

    [TestMethod]
    public async Task GrzybobranieRoom_AdminWithoutMembership_CanSendAndReadHistory()
    {
        var created = await _events.AddAsync(new Grzybobranie
        {
            Nazwa = "Wyprawa",
            Lokalizacja = "Las",
            DataOd = DateTime.UtcNow,
            DataDo = DateTime.UtcNow.AddHours(2),
        });
        var adminUser = await _users.AddAsync(new Grzybiarz
        {
            Email = "admin@example.com",
            Imie = "Anna",
            Nazwisko = "Admin",
            EmailConfirmed = true,
            Rola = RolaUzytkownika.Admin,
        });
        var admin = new UserContext(adminUser.Id, RolaUzytkownika.Admin);
        var roomId = ChatRooms.ForGrzybobranie(created.Id);

        var sent = await _service.SendAsync(roomId, "wiadomość admina", admin);
        var history = await _service.GetHistoryAsync(roomId, admin);

        Assert.AreEqual(roomId, sent.RoomId);
        Assert.HasCount(1, history);
        Assert.AreEqual("wiadomość admina", history[0].Body);
    }

    [TestMethod]
    public async Task GrzybobranieRoom_NonMemberUser_ThrowsForbidden()
    {
        var created = await _events.AddAsync(new Grzybobranie
        {
            Nazwa = "Wyprawa",
            Lokalizacja = "Las",
            DataOd = DateTime.UtcNow,
            DataDo = DateTime.UtcNow.AddHours(2),
        });
        var roomId = ChatRooms.ForGrzybobranie(created.Id);

        await Assert.ThrowsExactlyAsync<ForbiddenException>(() =>
            _service.SendAsync(roomId, "hej", _caller));
        await Assert.ThrowsExactlyAsync<ForbiddenException>(() =>
            _service.GetHistoryAsync(roomId, _caller));
    }

    [TestMethod]
    public async Task GrzybobranieRoom_AdminUnknownOrMissingRoom_ThrowsForbidden()
    {
        var adminUser = await _users.AddAsync(new Grzybiarz
        {
            Email = "admin@example.com",
            Imie = "Anna",
            Nazwisko = "Admin",
            EmailConfirmed = true,
            Rola = RolaUzytkownika.Admin,
        });
        var admin = new UserContext(adminUser.Id, RolaUzytkownika.Admin);

        await Assert.ThrowsExactlyAsync<ForbiddenException>(() =>
            _service.GetHistoryAsync("other-room", admin));
        await Assert.ThrowsExactlyAsync<ForbiddenException>(() =>
            _service.GetHistoryAsync(ChatRooms.ForGrzybobranie(9999), admin));
        await Assert.ThrowsExactlyAsync<ForbiddenException>(() =>
            _service.SendAsync(ChatRooms.ForGrzybobranie(9999), "hej", admin));
    }
}
