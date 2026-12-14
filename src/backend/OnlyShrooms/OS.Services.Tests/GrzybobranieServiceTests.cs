using OS.Interfaces.Events;
using OS.Model;
using OS.Model.Events;

namespace OS.Services.Tests;

[TestClass]
public sealed class GrzybobranieServiceTests
{
    private FakeGrzybobranieRepository _repository = null!;
    private RecordingDomainEventPublisher _eventPublisher = null!;
    private GrzybobranieService _service = null!;
    private readonly UserContext _caller = new(1, RolaUzytkownika.Uzytkownik);

    [TestInitialize]
    public void Initialize()
    {
        _repository = new FakeGrzybobranieRepository();
        _eventPublisher = new RecordingDomainEventPublisher();
        _service = new GrzybobranieService(_repository, _eventPublisher);
    }

    private static Grzybobranie Valid() => new()
    {
        Nazwa = "Borowiki",
        Opis = "Opis",
        Lokalizacja = "Las",
        DataOd = new DateTime(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc),
        DataDo = new DateTime(2026, 9, 1, 16, 0, 0, DateTimeKind.Utc),
        Status = GrzybobranieStatus.PLANOWANE,
    };

    [TestMethod]
    public async Task CreateAsync_TrimsTextAndIgnoresProvidedId()
    {
        var input = Valid();
        input.Id = 99;
        input.Nazwa = "  Borowiki  ";
        input.Lokalizacja = "  Las  ";
        input.Opis = "   ";

        var created = await _service.CreateAsync(input, _caller)
            ;

        Assert.AreEqual(1, created.Id);
        Assert.AreEqual("Borowiki", created.Nazwa);
        Assert.AreEqual("Las", created.Lokalizacja);
        Assert.IsNull(created.Opis);
    }

    [TestMethod]
    public async Task CreateAsync_AllowsSameStartAndEnd()
    {
        var input = Valid();
        input.DataDo = input.DataOd;

        var created = await _service.CreateAsync(input, _caller)
            ;

        Assert.AreEqual(created.DataOd, created.DataDo);
    }

    [TestMethod]
    public async Task CreateAsync_EndBeforeStart_Throws()
    {
        var input = Valid();
        input.DataDo = input.DataOd.AddMinutes(-1);

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() => _service.CreateAsync(input, _caller)
            );
        Assert.IsNull(_repository.LastAdded);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public async Task CreateAsync_BlankNazwa_Throws(string nazwa)
    {
        var input = Valid();
        input.Nazwa = nazwa;

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() => _service.CreateAsync(input, _caller)
            );
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public async Task CreateAsync_BlankLokalizacja_Throws(string lokalizacja)
    {
        var input = Valid();
        input.Lokalizacja = lokalizacja;

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() => _service.CreateAsync(input, _caller)
            );
    }

    [TestMethod]
    public async Task UpdateAsync_UsesRouteIdAndSavesChanges()
    {
        var created = await _service.CreateAsync(Valid(), _caller)
            ;

        var changes = Valid();
        changes.Id = 777;
        changes.Status = GrzybobranieStatus.ODROCZONE;
        var updated = await _service.UpdateAsync(created.Id, changes, _caller);

        Assert.IsNotNull(updated);
        Assert.AreEqual(created.Id, updated.Id);
        Assert.AreEqual(GrzybobranieStatus.ODROCZONE, updated.Status);
    }

    [TestMethod]
    public async Task UpdateAsync_UnknownId_ReturnsNull()
    {
        Assert.IsNull(await _service.UpdateAsync(404, Valid(), _caller));
        Assert.IsNull(await _service.UpdateAsync(404, Valid(), new UserContext(999, RolaUzytkownika.Admin)));
    }

    [TestMethod]
    public async Task AddMemberAsync_UnknownGrzybobranie_ThrowsValidationFailed()
    {
        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() =>
            _service.AddMemberAsync(404, 42, RolaWGrzybobraniu.Grzybiarz, _caller));
        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() =>
            _service.AddMemberAsync(404, 42, RolaWGrzybobraniu.Grzybiarz, new UserContext(999, RolaUzytkownika.Admin)));
    }

    [TestMethod]
    public async Task UpdateAsync_EndBeforeStart_ThrowsBeforeTouchingRepository()
    {
        var createGrzybobranie = await _service.CreateAsync(Valid(), _caller);

        createGrzybobranie.DataDo = createGrzybobranie.DataOd.AddDays(-1);

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() => _service.UpdateAsync(createGrzybobranie.Id, createGrzybobranie, _caller));
        Assert.IsNull(_repository.LastUpdated);
    }

    [TestMethod]
    public async Task GetAllAsync_ReturnsCreatedItems()
    {
        await _service.CreateAsync(Valid(), _caller);
        await _service.CreateAsync(Valid(), _caller);

        Assert.HasCount(2, await _service.GetAllAsync(_caller));
    }

    [TestMethod]
    public async Task RemoveMemberAsync_WhenRemoved_PublishesMemberRemovedEvent()
    {
        var publisher = new RecordingDomainEventPublisher();
        var service = new GrzybobranieService(_repository, publisher);
        var created = await service.CreateAsync(Valid(), _caller);
        await service.AddMemberAsync(created.Id, 42, RolaWGrzybobraniu.Grzybiarz, _caller);

        var removed = await service.RemoveMemberAsync(created.Id, 42, _caller);

        Assert.IsTrue(removed);
        Assert.HasCount(1, publisher.Events);
        Assert.AreEqual(new GrzybobranieMemberRemovedEvent(created.Id, 42), publisher.Events[0]);
    }

    [TestMethod]
    public async Task UpdateMemberRoleAsync_LastOrganizer_ThrowsForbidden()
    {
        var created = await _service.CreateAsync(Valid(), _caller);

        await Assert.ThrowsExactlyAsync<ForbiddenException>(() =>
            _service.UpdateMemberRoleAsync(created.Id, _caller.UserId, RolaWGrzybobraniu.Grzybiarz, _caller));
    }

    [TestMethod]
    public async Task RemoveMemberAsync_LastOrganizerByAdmin_ThrowsForbiddenAndDoesNotPublishEvent()
    {
        var publisher = new RecordingDomainEventPublisher();
        var service = new GrzybobranieService(_repository, publisher);
        var created = await service.CreateAsync(Valid(), _caller);
        var admin = new UserContext(999, RolaUzytkownika.Admin);

        await Assert.ThrowsExactlyAsync<ForbiddenException>(() =>
            service.RemoveMemberAsync(created.Id, _caller.UserId, admin));
        Assert.IsEmpty(publisher.Events);
    }

    [TestMethod]
    public async Task RemoveMemberAsync_RegularMemberSelfRemoval_SucceedsAndPublishesEvent()
    {
        var publisher = new RecordingDomainEventPublisher();
        var service = new GrzybobranieService(_repository, publisher);
        var created = await service.CreateAsync(Valid(), _caller);
        var member = new UserContext(42, RolaUzytkownika.Uzytkownik);
        await service.AddMemberAsync(created.Id, member.UserId, RolaWGrzybobraniu.Grzybiarz, _caller);

        var removed = await service.RemoveMemberAsync(created.Id, member.UserId, member);

        Assert.IsTrue(removed);
        Assert.IsFalse(await _repository.IsMemberAsync(created.Id, member.UserId));
        Assert.HasCount(1, publisher.Events);
        Assert.AreEqual(new GrzybobranieMemberRemovedEvent(created.Id, member.UserId), publisher.Events[0]);
    }

    [TestMethod]
    public async Task RemoveMemberAsync_OrganizerSelfRemovalAfterPromotingAnotherOrganizer_SucceedsAndPublishesEvent()
    {
        var publisher = new RecordingDomainEventPublisher();
        var service = new GrzybobranieService(_repository, publisher);
        var created = await service.CreateAsync(Valid(), _caller);
        await service.AddMemberAsync(created.Id, 42, RolaWGrzybobraniu.Grzybiarz, _caller);
        await service.UpdateMemberRoleAsync(created.Id, 42, RolaWGrzybobraniu.Organizator, _caller);

        var removed = await service.RemoveMemberAsync(created.Id, _caller.UserId, _caller);

        Assert.IsTrue(removed);
        Assert.IsFalse(await _repository.IsMemberAsync(created.Id, _caller.UserId));
        Assert.IsTrue(await _repository.IsOrganizerAsync(created.Id, 42));
        Assert.HasCount(1, publisher.Events);
        Assert.AreEqual(new GrzybobranieMemberRemovedEvent(created.Id, _caller.UserId), publisher.Events[0]);
    }

    [TestMethod]
    public async Task RemoveMemberAsync_LastOrganizerSelfRemoval_ThrowsForbiddenAndDoesNotPublishEvent()
    {
        var publisher = new RecordingDomainEventPublisher();
        var service = new GrzybobranieService(_repository, publisher);
        var created = await service.CreateAsync(Valid(), _caller);

        await Assert.ThrowsExactlyAsync<ForbiddenException>(() =>
            service.RemoveMemberAsync(created.Id, _caller.UserId, _caller));
        Assert.IsTrue(await _repository.IsMemberAsync(created.Id, _caller.UserId));
        Assert.IsEmpty(publisher.Events);
    }

    [TestMethod]
    public async Task RemoveMemberAsync_NonMemberSelfRemoval_ReturnsFalse()
    {
        var publisher = new RecordingDomainEventPublisher();
        var service = new GrzybobranieService(_repository, publisher);
        var created = await service.CreateAsync(Valid(), _caller);
        var outsider = new UserContext(99, RolaUzytkownika.Uzytkownik);

        var removed = await service.RemoveMemberAsync(created.Id, outsider.UserId, outsider);

        Assert.IsFalse(removed);
        Assert.IsEmpty(publisher.Events);
    }

    [TestMethod]
    public async Task RemoveMemberAsync_RegularMemberRemovingAnotherMember_ThrowsForbidden()
    {
        var created = await _service.CreateAsync(Valid(), _caller);
        var member = new UserContext(42, RolaUzytkownika.Uzytkownik);
        await _service.AddMemberAsync(created.Id, member.UserId, RolaWGrzybobraniu.Grzybiarz, _caller);
        await _service.AddMemberAsync(created.Id, 43, RolaWGrzybobraniu.Grzybiarz, _caller);

        await Assert.ThrowsExactlyAsync<ForbiddenException>(() =>
            _service.RemoveMemberAsync(created.Id, 43, member));
    }

    [TestMethod]
    public async Task UpdateMemberRoleAndRemoveMember_UnknownMember_ReturnsFalse()
    {
        var created = await _service.CreateAsync(Valid(), _caller);

        Assert.IsFalse(await _service.UpdateMemberRoleAsync(created.Id, 999, RolaWGrzybobraniu.Grzybiarz, _caller));
        Assert.IsFalse(await _service.RemoveMemberAsync(created.Id, 999, _caller));
    }

    private sealed class RecordingDomainEventPublisher : IDomainEventPublisher
    {
        public List<object> Events { get; } = [];

        public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        {
            Events.Add(domainEvent!);
            return Task.CompletedTask;
        }
    }
}
