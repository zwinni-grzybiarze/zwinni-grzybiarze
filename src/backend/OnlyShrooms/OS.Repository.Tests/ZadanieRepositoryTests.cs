using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OS.Entities;
using OS.Model;
using OS.Repository.Repositories;
using GrzybobranieStatus = OS.Entities.GrzybobranieStatus;
using RolaUzytkownika = OS.Model.RolaUzytkownika;
using RolaWGrzybobraniu = OS.Entities.RolaWGrzybobraniu;
using ZadanieStatus = OS.Model.ZadanieStatus;

namespace OS.Repository.Tests;

[TestClass]
public sealed class ZadanieRepositoryTests
{
    private SqliteConnection _connection = null!;
    private OsDbContext _context = null!;
    private ZadanieRepository _repository = null!;

    [TestInitialize]
    public async Task Initialize()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<OsDbContext>().UseSqlite(_connection).Options;
        _context = new OsDbContext(options);
        await _context.Database.MigrateAsync();

        _repository = new ZadanieRepository(_context);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        await _context.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private static Zadanie Create(string nazwa = "Kupić śliwki",
        ZadanieStatus status = ZadanieStatus.Otwarte) => new()
    {
        Nazwa = nazwa,
        Opis = "Opis zadania",
        Status = status,
    };

    [TestMethod]
    public async Task AddAsync_AssignsIdAndPersistsAllFields()
    {
        var added = await _repository.AddAsync(Create());

        Assert.IsGreaterThan(0, added.Id);

        var loaded = await _repository.GetByIdAsync(added.Id);
        Assert.IsNotNull(loaded);
        Assert.AreEqual("Kupić śliwki", loaded.Nazwa);
        Assert.AreEqual("Opis zadania", loaded.Opis);
        Assert.AreEqual(ZadanieStatus.Otwarte, loaded.Status);
    }

    [TestMethod]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        Assert.IsNull(await _repository.GetByIdAsync(12345));
    }

    [TestMethod]
    public async Task GetAllAsync_ReturnsAllItems()
    {
        await _repository.AddAsync(Create("Pierwsze"));
        await _repository.AddAsync(Create("Drugie"));

        var all = await _repository.GetAllAsync();

        CollectionAssert.AreEquivalent(new[] { "Pierwsze", "Drugie" }, all.Select(g => g.Nazwa).ToArray());
    }

    [TestMethod]
    public async Task GetFilteredAsync_ReturnsTasksCreatedOrAssignedToUser()
    {
        var currentUser = new GrzybiarzEntity
        {
            Email = "current@example.test",
            Imie = "Ada",
            Nazwisko = "Las",
        };
        var otherUser = new GrzybiarzEntity
        {
            Email = "other@example.test",
            Imie = "Jan",
            Nazwisko = "Las",
        };
        _context.Grzybiarze.AddRange(currentUser, otherUser);
        await _context.SaveChangesAsync();

        var createdByCurrentUser = Create("Created by me");
        createdByCurrentUser.CreatedById = currentUser.Id;
        await _repository.AddAsync(createdByCurrentUser);

        var assignedToCurrentUser = Create("Assigned to me");
        assignedToCurrentUser.CreatedById = otherUser.Id;
        assignedToCurrentUser.AssignedToId = currentUser.Id;
        await _repository.AddAsync(assignedToCurrentUser);

        var unrelated = Create("Unrelated");
        unrelated.CreatedById = otherUser.Id;
        unrelated.AssignedToId = otherUser.Id;
        await _repository.AddAsync(unrelated);

        var filtered = await _repository.GetFilteredAsync(
            currentUser.Id,
            assignedToMe: true,
            createdByMe: true);

        CollectionAssert.AreEquivalent(
            new[] { "Created by me", "Assigned to me" },
            filtered.Select(task => task.Nazwa).ToArray());
    }

    [TestMethod]
    public async Task UpdateAsync_ChangesFieldsAndKeepsId()
    {
        var added = await _repository.AddAsync(Create());

        added.Nazwa = "Zmieniony tytuł";
        added.Opis = null;
        added.Status = ZadanieStatus.Zamknięte;
        var updated = await _repository.UpdateAsync(added);

        Assert.IsNotNull(updated);
        Assert.AreEqual(added.Id, updated.Id);

        var loaded = await _repository.GetByIdAsync(added.Id);
        Assert.IsNotNull(loaded);
        Assert.AreEqual("Zmieniony tytuł", loaded.Nazwa);
        Assert.IsNull(loaded.Opis);
        Assert.AreEqual(ZadanieStatus.Zamknięte, loaded.Status);
    }

    [TestMethod]
    public async Task UpdateAsync_UnknownId_ReturnsNull()
    {
        var missing = Create();
        missing.Id = 12345;

        Assert.IsNull(await _repository.UpdateAsync(missing));
    }

    [TestMethod]
    public async Task UpdateAsync_OmittedOwnershipFields_PreservesThem()
    {
        var creator = new GrzybiarzEntity
        {
            Email = "creator@example.test",
            Imie = "Ada",
            Nazwisko = "Las",
        };
        var assignee = new GrzybiarzEntity
        {
            Email = "assignee@example.test",
            Imie = "Jan",
            Nazwisko = "Las",
        };
        _context.Grzybiarze.AddRange(creator, assignee);
        await _context.SaveChangesAsync();

        var task = Create();
        task.CreatedById = creator.Id;
        task.AssignedToId = assignee.Id;
        var added = await _repository.AddAsync(task);

        var changes = Create("Zmienione");
        changes.Id = added.Id;
        changes.CreatedById = 999;
        changes.AssignedToId = null;
        var updated = await _repository.UpdateAsync(changes, default, true, false, creator.Id);

        Assert.IsNotNull(updated);
        Assert.AreEqual(creator.Id, updated.CreatedById);
        Assert.AreEqual(assignee.Id, updated.AssignedToId);
    }

    [TestMethod]
    public async Task UpdateAsync_OwnedTaskByAnotherUser_ReturnsNull()
    {
        var creator = new GrzybiarzEntity
        {
            Email = "owner@example.test",
            Imie = "Owner",
            Nazwisko = "User",
        };
        _context.Grzybiarze.Add(creator);
        await _context.SaveChangesAsync();

        var task = Create();
        task.CreatedById = creator.Id;
        var added = await _repository.AddAsync(task);
        var changes = Create("Nieuprawniona zmiana");
        changes.Id = added.Id;

        var updated = await _repository.UpdateAsync(changes, default, true, true, 7);

        Assert.IsNull(updated);
        var loaded = await _repository.GetByIdAsync(added.Id);
        Assert.AreEqual(added.Nazwa, loaded!.Nazwa);
    }

    [TestMethod]
    public async Task UpdateAsync_ExplicitNullAssignedToId_ClearsAssignment()
    {
        var assignee = new GrzybiarzEntity
        {
            Email = "assigned@example.test",
            Imie = "Ada",
            Nazwisko = "Las",
        };
        _context.Grzybiarze.Add(assignee);
        await _context.SaveChangesAsync();

        var task = Create();
        task.AssignedToId = assignee.Id;
        var added = await _repository.AddAsync(task);
        var changes = Create("Odłączone");
        changes.Id = added.Id;
        changes.AssignedToId = null;

        var updated = await _repository.UpdateAsync(changes, default, true, true);

        Assert.IsNotNull(updated);
        Assert.IsNull(updated.AssignedToId);
    }

    [TestMethod]
    public void ZadanieStatus_NamesDoNotExceedDatabaseLimit()
    {
        var statusProperty = _context.Model
            .FindEntityType(typeof(ZadanieEntity))!
            .FindProperty(nameof(ZadanieEntity.Status));

        Assert.IsNotNull(statusProperty);

        var maxLength = statusProperty.GetMaxLength();

        Assert.IsNotNull(maxLength);

        var statusNames = Enum.GetNames<Entities.ZadanieStatus>();

        foreach (var status in statusNames)
        {
            Assert.IsTrue(
                status.Length <= maxLength.Value,
                $"Status '{status}' ma {status.Length} znaków, " +
                $"a maksymalna długość w bazie wynosi {maxLength.Value}."
            );
        }
    }

    [TestMethod]
    public async Task GetAllAsync_NonAdminUnfiltered_ReturnsJoinedForayAndOwnStandaloneTasks()
    {
        var userId = await SeedVisibilityDataAsync();
        var user = new UserContext(userId, RolaUzytkownika.Uzytkownik);

        var tasks = await _repository.GetAllAsync(user);

        CollectionAssert.AreEquivalent(
            new[] { "Standalone assigned", "Standalone created", "In joined foray" },
            tasks.Select(t => t.Nazwa).ToArray());
    }

    [TestMethod]
    public async Task GetAllAsync_NonAdminFiltered_ReturnsAssignedTasks()
    {
        var userId = await SeedVisibilityDataAsync();
        var user = new UserContext(userId, RolaUzytkownika.Uzytkownik);

        var tasks = await _repository.GetAllAsync(user, assignedToMe: true, createdByMe: false);

        CollectionAssert.AreEquivalent(
            new[] { "Standalone assigned" },
            tasks.Select(t => t.Nazwa).ToArray());
    }

    [TestMethod]
    public async Task GetAllAsync_NonAdminFiltered_ReturnsCreatedTasks()
    {
        var userId = await SeedVisibilityDataAsync();
        var user = new UserContext(userId, RolaUzytkownika.Uzytkownik);

        var tasks = await _repository.GetAllAsync(user, false, true);

        CollectionAssert.AreEquivalent(
            new[] { "Standalone created" },
            tasks.Select(t => t.Nazwa).ToArray());
    }

    [TestMethod]
    public async Task GetAllAsync_Admin_ReturnsAllTasks()
    {
        var userId = await SeedVisibilityDataAsync();
        var user = new UserContext(userId, RolaUzytkownika.Admin);

        var tasks = await _repository.GetAllAsync(user);

        CollectionAssert.AreEquivalent(
            new[] { "Standalone assigned", "Standalone created", "In joined foray", "In other foray", "Other standalone" },
            tasks.Select(t => t.Nazwa).ToArray());
    }
    [TestMethod]
    public async Task GetAllAsync_AdminFiltered_ReturnsAssignedAndCreatedTasks()
    {
        var userId = await SeedVisibilityDataAsync();
        var user = new UserContext(userId, RolaUzytkownika.Admin);

        var tasks = await _repository.GetAllAsync(user, true, true);

        CollectionAssert.AreEquivalent(
            new[] { "Standalone assigned", "Standalone created" },
            tasks.Select(t => t.Nazwa).ToArray());
    }

    private async Task<int> SeedVisibilityDataAsync()
    {
        var currentUser = new GrzybiarzEntity
        {
            Email = "member@example.test",
            Imie = "Ada",
            Nazwisko = "Las",
        };
        var otherUser = new GrzybiarzEntity
        {
            Email = "member2@example.test",
            Imie = "Jan",
            Nazwisko = "Bor",
        };
        _context.Grzybiarze.AddRange(currentUser, otherUser);
        await _context.SaveChangesAsync();

        var joinedForay = new GrzybobranieEntity
        {
            Nazwa = "Moja wyprawa",
            Lokalizacja = "Las",
            DataOd = new DateTime(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc),
            DataDo = new DateTime(2026, 9, 1, 16, 0, 0, DateTimeKind.Utc),
            Status = GrzybobranieStatus.PLANOWANE,
            CreatedById = otherUser.Id,
        };
        var otherForay = new GrzybobranieEntity
        {
            Nazwa = "Cudza wyprawa",
            Lokalizacja = "Bór",
            DataOd = new DateTime(2026, 9, 2, 8, 0, 0, DateTimeKind.Utc),
            DataDo = new DateTime(2026, 9, 2, 16, 0, 0, DateTimeKind.Utc),
            Status = GrzybobranieStatus.PLANOWANE,
            CreatedById = otherUser.Id,
        };
        _context.Grzybobrania.AddRange(joinedForay, otherForay);
        await _context.SaveChangesAsync();

        _context.GrzybobranieMembers.Add(new GrzybobranieMemberEntity
        {
            GrzybobranieId = joinedForay.Id,
            GrzybiarzId = currentUser.Id,
            Rola = RolaWGrzybobraniu.Grzybiarz,
            JoinedAtUtc = DateTime.UtcNow,
        });
        await _context.SaveChangesAsync();

        var standaloneAssigned = Create("Standalone assigned");
        standaloneAssigned.CreatedById = otherUser.Id;
        standaloneAssigned.AssignedToId = currentUser.Id;
        await _repository.AddAsync(standaloneAssigned);

        var standaloneCreated = Create("Standalone created");
        standaloneCreated.CreatedById = currentUser.Id;
        await _repository.AddAsync(standaloneCreated);

        var taskInJoinedForay = Create("In joined foray");
        taskInJoinedForay.GrzybobranieId = joinedForay.Id;
        taskInJoinedForay.CreatedById = otherUser.Id;
        taskInJoinedForay.AssignedToId = otherUser.Id;
        await _repository.AddAsync(taskInJoinedForay);

        var taskInOtherForay = Create("In other foray");
        taskInOtherForay.GrzybobranieId = otherForay.Id;
        taskInOtherForay.CreatedById = otherUser.Id;
        await _repository.AddAsync(taskInOtherForay);

        var otherStandalone = Create("Other standalone");
        otherStandalone.CreatedById = otherUser.Id;
        otherStandalone.AssignedToId = otherUser.Id;
        await _repository.AddAsync(otherStandalone);

        return currentUser.Id;
    }
}
