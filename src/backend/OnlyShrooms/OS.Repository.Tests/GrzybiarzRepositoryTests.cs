using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OS.Model;
using OS.Repository.Repositories;

namespace OS.Repository.Tests;

[TestClass]
public class GrzybiarzRepositoryTests
{
    private SqliteConnection _connection = null!;
    private OsDbContext _context = null!;
    private GrzybiarzRepository _repository = null!;

    [TestInitialize]
    public async Task Initialize()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<OsDbContext>().UseSqlite(_connection).Options;
        _context = new OsDbContext(options);
        await _context.Database.MigrateAsync();

        _repository = new GrzybiarzRepository(_context);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        await _context.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private static Grzybiarz Create() => new()
    {
        Email = "newEmail@com.com",
        Imie = "Amadeusz",
        Nazwisko = "Mozart",
    };

    [TestMethod]
    public async Task GetOrCreate_ProperModel_CreateNewEntity()
    {
        var grzybiarz = Create();

        var addedGrzybiarz = await _repository.AddAsync(grzybiarz);

        Assert.IsNotNull(addedGrzybiarz);
        Assert.AreEqual(grzybiarz.Imie, addedGrzybiarz.Imie);
        Assert.AreEqual(grzybiarz.Nazwisko, addedGrzybiarz.Nazwisko);
        Assert.AreEqual(grzybiarz.Email, addedGrzybiarz.Email);
    }

    [TestMethod]
    public async Task GetAllAsync_ReturnsExistingUsers()
    {
        var added = await _repository.AddAsync(Create());

        var users = await _repository.GetAllAsync();

        Assert.AreEqual(1, users.Count);
        Assert.AreEqual(added.Id, users[0].Id);
    }

    [TestMethod]
    public async Task GetOrCreate_AddDuplicatedChangedEntity_ReturnsExistingEntity()
    {
        var grzybiarz = Create();

        var addedGrzybiarz = await _repository.AddAsync(grzybiarz)
                             ?? throw new AssertFailedException("Expected grzybiarz to exist.");
        var duplicate = new Grzybiarz
        {
            Email = addedGrzybiarz.Email,
            Imie = "Andrzej",
            Nazwisko = "Mozart"
        };
        var result = await _repository.GetByEmailAsync(duplicate.Email);

        Assert.IsNotNull(result);
        Assert.AreEqual(result.Email, addedGrzybiarz.Email);
        Assert.AreEqual(result.Id, addedGrzybiarz.Id);
        Assert.AreEqual(result.Imie, addedGrzybiarz.Imie);
    }

    [TestMethod]
    public async Task GetOrCreate_ConcurrentWrite_WriteNewerEntity()
    {
        var first = Create();
        var second = Create();

        second.Imie = "Jan";

        var options = new DbContextOptionsBuilder<OsDbContext>().UseSqlite(_connection).Options;
        var repository1 = new GrzybiarzRepository(new OsDbContext(options));
        var repository2 = new GrzybiarzRepository(new OsDbContext(options));

        var results = await Task.WhenAll(
            repository1.AddAsync(first),
            repository2.AddAsync(second)
        );
        var firstResult = results[0] ?? throw new AssertFailedException("First result is null.");
        var secondResult = results[1] ?? throw new AssertFailedException("Second result is null.");

        Assert.AreEqual(1, await _context.Grzybiarze.CountAsync());
        Assert.AreEqual(firstResult.Id, secondResult.Id);
        Assert.AreEqual(firstResult.Imie, secondResult.Imie);
    }

    [TestMethod]
    public async Task AddAsync_StoresGoogleSubject_AndLookupBySubjectWorks()
    {
        var grzybiarz = Create();
        grzybiarz.GoogleSubject = "sub-123";

        await _repository.AddAsync(grzybiarz);
        var found = await _repository.GetByGoogleSubjectAsync("sub-123");

        Assert.IsNotNull(found);
        Assert.AreEqual(grzybiarz.Email, found.Email);
    }

    [TestMethod]
    public async Task AddAsync_SameSubjectDifferentEmail_ReturnsExistingBySubject()
    {
        var first = Create();
        first.GoogleSubject = "sub-123";
        var added = await _repository.AddAsync(first);

        var second = Create();
        second.Email = "changed@com.com";
        second.GoogleSubject = "sub-123";
        var result = await _repository.AddAsync(second);

        Assert.AreEqual(added.Id, result.Id);
        Assert.AreEqual(1, await _context.Grzybiarze.CountAsync());
    }

    [TestMethod]
    public async Task Database_RejectsDuplicateEmail()
    {
        _context.Grzybiarze.Add(new OS.Entities.GrzybiarzEntity { Email = "dup@com.com", Imie = "A", Nazwisko = "B" });
        _context.Grzybiarze.Add(new OS.Entities.GrzybiarzEntity { Email = "dup@com.com", Imie = "C", Nazwisko = "D" });

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }

    [TestMethod]
    public async Task Database_RejectsDuplicateGoogleSubject()
    {
        _context.Grzybiarze.Add(new OS.Entities.GrzybiarzEntity { Email = "a@com.com", GoogleSubject = "s", Imie = "A", Nazwisko = "B" });
        _context.Grzybiarze.Add(new OS.Entities.GrzybiarzEntity { Email = "b@com.com", GoogleSubject = "s", Imie = "C", Nazwisko = "D" });

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }

    [TestMethod]
    public async Task UpdateAsync_ChangesNamesAndSubject()
    {
        var added = await _repository.AddAsync(Create());
        added.GoogleSubject = "sub-9";
        added.Imie = "Nowe";

        var updated = await _repository.UpdateAsync(added);

        Assert.IsNotNull(updated);
        Assert.AreEqual("sub-9", updated.GoogleSubject);
        Assert.AreEqual("Nowe", updated.Imie);
    }

    [TestMethod]
    public async Task UpdateAsync_UnknownId_Throws()
    {
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => _repository.UpdateAsync(new Grzybiarz { Id = 999, Email = "x@com.com" }));
    }
}
