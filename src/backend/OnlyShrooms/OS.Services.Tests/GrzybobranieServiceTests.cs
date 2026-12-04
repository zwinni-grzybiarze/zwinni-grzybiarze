using OS.Model;

namespace OS.Services.Tests;

[TestClass]
public sealed class GrzybobranieServiceTests
{
    private FakeGrzybobranieRepository _repository = null!;
    private GrzybobranieService _service = null!;
    private readonly UserContext _caller = new(1, RolaUzytkownika.Uzytkownik);

    [TestInitialize]
    public void Initialize()
    {
        _repository = new FakeGrzybobranieRepository();
        _service = new GrzybobranieService(_repository);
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
        await Assert.ThrowsExactlyAsync<ForbiddenException>(() => _service.UpdateAsync(404, Valid(), _caller));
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
}
