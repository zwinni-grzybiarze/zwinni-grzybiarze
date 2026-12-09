using OS.Model;

namespace OS.Services.Tests;

[TestClass]
public sealed class ZadanieServiceTests
{
    private FakeZadanieRepository _repository = null!;
    private FakeGrzybobranieRepository _grzybobranieRepository = null!;
    private FakeGrzybiarzRepository _grzybiarzRepository = null!;
    private ZadanieService _service = null!;
    private int _creatorId;

    [TestInitialize]
    public async Task Initialize()
    {
        _repository = new FakeZadanieRepository();
        _grzybobranieRepository = new FakeGrzybobranieRepository();
        _grzybiarzRepository = new FakeGrzybiarzRepository();
        _creatorId = (await _grzybiarzRepository.AddAsync(new Grzybiarz
        {
            Email = "creator@example.test",
            Imie = "Ada",
            Nazwisko = "Las",
        })).Id;
        _service = new ZadanieService(
            _repository,
            _grzybobranieRepository,
            _grzybiarzRepository);
    }

    private Zadanie Valid() => new()
    {
        Nazwa = "Maślaki",
        Opis = "Opis",
        Status = ZadanieStatus.Otwarte,
        CreatedById = _creatorId,
    };

    [TestMethod]
    public async Task CreateAsync_TrimsTextAndIgnoresProvidedId()
    {
        var input = Valid();
        input.Id = 99;
        input.Nazwa = "  Maślaki  ";
        input.Opis = "   ";

        var created = await _service.CreateAsync(input);

        Assert.AreEqual(1, created.Id);
        Assert.AreEqual("Maślaki", created.Nazwa);
        Assert.IsNull(created.Opis);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public async Task CreateAsync_BlankNazwa_Throws(string nazwa)
    {
        var input = Valid();
        input.Nazwa = nazwa;

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() => _service.CreateAsync(input));
    }

    [TestMethod]
    public async Task CreateAsync_MissingCreator_ThrowsBeforeAdding()
    {
        var input = Valid();
        input.CreatedById = null;

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(
            () => _service.CreateAsync(input));

        Assert.IsNull(_repository.LastAdded);
    }

    [TestMethod]
    public async Task CreateAsync_UnknownCreator_ThrowsBeforeAdding()
    {
        var input = Valid();
        input.CreatedById = 404;

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(
            () => _service.CreateAsync(input));

        Assert.IsNull(_repository.LastAdded);
    }

    [TestMethod]
    public async Task CreateAsync_UnknownGrzybobranieId_ThrowsBeforeAdding()
    {
        var input = Valid();
        input.GrzybobranieId = 404;

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() => _service.CreateAsync(input));

        Assert.IsNull(_repository.LastAdded);
    }

    [TestMethod]
    public async Task CreateAsync_UnknownAssignedToId_ThrowsBeforeAdding()
    {
        var input = Valid();
        input.AssignedToId = 404;

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() => _service.CreateAsync(input));

        Assert.IsNull(_repository.LastAdded);
    }

    [TestMethod]
    public async Task CreateAsync_ExistingAssignedToId_SavesAssignment()
    {
        var grzybiarz = await _grzybiarzRepository.AddAsync(new Grzybiarz
        {
            Email = "assigned@example.com",
            Imie = "Ada",
            Nazwisko = "Las",
        });
        var input = Valid();
        input.AssignedToId = grzybiarz.Id;

        var created = await _service.CreateAsync(input);

        Assert.AreEqual(grzybiarz.Id, created.AssignedToId);
    }

    [TestMethod]
    public async Task CreateAsync_AssignedToNonMemberOfGrzybobranie_Throws()
    {
        var grzybobranie = await _grzybobranieRepository.AddAsync(new Grzybobranie
        {
            Nazwa = "Wyprawa",
            Lokalizacja = "Las",
            DataOd = new DateTime(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc),
            DataDo = new DateTime(2026, 9, 1, 16, 0, 0, DateTimeKind.Utc),
            Status = GrzybobranieStatus.PLANOWANE,
        });
        var outsider = await _grzybiarzRepository.AddAsync(new Grzybiarz
        {
            Email = "outsider@example.com",
            Imie = "Ola",
            Nazwisko = "Las",
        });
        var input = Valid();
        input.GrzybobranieId = grzybobranie.Id;
        input.AssignedToId = outsider.Id;

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(() => _service.CreateAsync(input));
        Assert.IsNull(_repository.LastAdded);
    }

    [TestMethod]
    public async Task CreateAsync_AssignedToMemberOfGrzybobranie_SavesAssignment()
    {
        var grzybobranie = await _grzybobranieRepository.AddAsync(new Grzybobranie
        {
            Nazwa = "Wyprawa",
            Lokalizacja = "Las",
            DataOd = new DateTime(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc),
            DataDo = new DateTime(2026, 9, 1, 16, 0, 0, DateTimeKind.Utc),
            Status = GrzybobranieStatus.PLANOWANE,
        });
        var member = await _grzybiarzRepository.AddAsync(new Grzybiarz
        {
            Email = "member@example.com",
            Imie = "Ada",
            Nazwisko = "Las",
        });
        await _grzybobranieRepository.AddCzlonekAsync(grzybobranie.Id, member.Id);
        var input = Valid();
        input.GrzybobranieId = grzybobranie.Id;
        input.AssignedToId = member.Id;

        var created = await _service.CreateAsync(input);

        Assert.AreEqual(member.Id, created.AssignedToId);
        Assert.AreEqual(grzybobranie.Id, created.GrzybobranieId);
    }

    [TestMethod]
    public async Task UpdateAsync_UsesRouteIdAndSavesChanges()
    {
        var created = await _service.CreateAsync(Valid());

        var changes = Valid();
        changes.Id = 777;
        changes.Opis = "Nowy opis";
        changes.Status = ZadanieStatus.Zamknięte;
        var updated = await _service.UpdateAsync(
            created.Id,
            changes,
            authorizedCreatedById: _creatorId);

        Assert.IsNotNull(updated);
        Assert.AreEqual(created.Id, updated.Id);
        Assert.AreEqual("Nowy opis", updated.Opis);
        Assert.AreEqual(ZadanieStatus.Zamknięte, updated.Status);
    }

    [TestMethod]
    public async Task UpdateAsync_UnknownId_ReturnsNull()
    {
        Assert.IsNull(await _service.UpdateAsync(404, Valid()));
    }

    [TestMethod]
    public async Task UpdateAsync_UnknownGrzybobranieId_ThrowsBeforeUpdating()
    {
        var created = await _service.CreateAsync(Valid());
        var changes = Valid();
        changes.GrzybobranieId = 404;

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(
            () => _service.UpdateAsync(
                created.Id,
                changes,
                authorizedCreatedById: _creatorId));

        Assert.IsNull(_repository.LastUpdated);
    }

    [TestMethod]
    public async Task UpdateAsync_UnknownAssignedToId_ThrowsBeforeUpdating()
    {
        var created = await _service.CreateAsync(Valid());
        var changes = Valid();
        changes.AssignedToId = 404;

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(
            () => _service.UpdateAsync(
                created.Id,
                changes,
                authorizedCreatedById: _creatorId));

        Assert.IsNull(_repository.LastUpdated);
    }

    [TestMethod]
    public async Task UpdateAsync_OmittedAssignedToId_PreservesExistingAssignment()
    {
        var grzybiarz = await _grzybiarzRepository.AddAsync(new Grzybiarz
        {
            Email = "preserved@example.com",
            Imie = "Ada",
            Nazwisko = "Las",
        });
        var created = Valid();
        created.AssignedToId = grzybiarz.Id;
        var task = await _service.CreateAsync(created);

        var updated = await _service.UpdateAsync(
            task.Id,
            Valid(),
            default,
            true,
            false,
            _creatorId);

        Assert.IsNotNull(updated);
        Assert.AreEqual(grzybiarz.Id, updated.AssignedToId);
    }

    [TestMethod]
    public async Task UpdateAsync_NullAssignedToId_ClearsExistingAssignment()
    {
        var grzybiarz = await _grzybiarzRepository.AddAsync(new Grzybiarz
        {
            Email = "cleared@example.com",
            Imie = "Ada",
            Nazwisko = "Las",
        });
        var created = Valid();
        created.AssignedToId = grzybiarz.Id;
        var task = await _service.CreateAsync(created);
        var changes = Valid();
        changes.AssignedToId = null;

        var updated = await _service.UpdateAsync(
            task.Id,
            changes,
            default,
            true,
            true,
            _creatorId);

        Assert.IsNotNull(updated);
        Assert.IsNull(updated.AssignedToId);
    }

    [TestMethod]
    public async Task UpdateAsync_OwnedTaskByCreator_SavesChanges()
    {
        var owner = await _grzybiarzRepository.AddAsync(new Grzybiarz
        {
            Email = "owner@example.test",
            Imie = "Ada",
            Nazwisko = "Las",
        });
        var task = Valid();
        task.CreatedById = owner.Id;
        var created = await _service.CreateAsync(task);

        var updated = await _service.UpdateAsync(
            created.Id,
            Valid(),
            default,
            true,
            true,
            owner.Id);

        Assert.IsNotNull(updated);
    }

    [TestMethod]
    public async Task UpdateAsync_OwnedTaskByAnotherUser_ThrowsForbidden()
    {
        var owner = await _grzybiarzRepository.AddAsync(new Grzybiarz
        {
            Email = "owner-only@example.test",
            Imie = "Ada",
            Nazwisko = "Las",
        });
        var task = Valid();
        task.CreatedById = owner.Id;
        var created = await _service.CreateAsync(task);

        await Assert.ThrowsExactlyAsync<ForbiddenException>(
            () => _service.UpdateAsync(
                created.Id,
                Valid(),
                default,
                true,
                true,
                owner.Id + 1));

        Assert.IsNull(_repository.LastUpdated);
    }

    [TestMethod]
    public async Task UpdateAsync_UnownedTaskByAnotherUser_SavesChanges()
    {
        var legacyTask = Valid();
        legacyTask.CreatedById = null;
        var created = await _repository.AddAsync(legacyTask);

        var updated = await _service.UpdateAsync(
            created.Id,
            Valid(),
            default,
            true,
            true,
            7);

        Assert.IsNotNull(updated);
    }

    [TestMethod]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        Assert.IsNull(await _service.GetByIdAsync(404));
    }

    [TestMethod]
    public async Task GetAllAsync_ReturnsCreatedItems()
    {
        await _service.CreateAsync(Valid());
        await _service.CreateAsync(Valid());

        Assert.HasCount(2, await _service.GetAllAsync());
    }
}
