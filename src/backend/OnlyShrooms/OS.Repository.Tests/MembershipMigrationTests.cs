using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using OS.Model;
using OS.Repository.Repositories;
using RolaUzytkownika = OS.Model.RolaUzytkownika;
using RolaWGrzybobraniu = OS.Entities.RolaWGrzybobraniu;

namespace OS.Repository.Tests;

[TestClass]
public sealed class MembershipMigrationTests
{
    private SqliteConnection _connection = null!;
    private OsDbContext _context = null!;

    [TestInitialize]
    public async Task Initialize()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<OsDbContext>().UseSqlite(_connection).Options;
        _context = new OsDbContext(options);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        await _context.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private IMigrator GetMigrator() => _context.Database.GetInfrastructure().GetRequiredService<IMigrator>();

    [TestMethod]
    public async Task MigrateFromPreMembership_BackfillsAssignedToIdAndPreservesOrganizer()
    {
        var migrator = GetMigrator();
        await migrator.MigrateAsync("20261129200000_NormalizeGrzybobranieStatus");

        await _context.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO Grzybiarze (Id, Email, Imie, Nazwisko, EmailConfirmed) VALUES
                (1, 'creator@example.test', 'Jan', 'Kowalski', 1),
                (2, 'assignee@example.test', 'Anna', 'Nowak', 1),
                (3, 'selfassigned@example.test', 'Piotr', 'Zieliński', 1);

            INSERT INTO Grzybobrania (Id, Nazwa, Lokalizacja, DataOd, DataDo, Status) VALUES
                (10, 'With Creator', 'Las A', '2026-09-01T08:00:00Z', '2026-09-01T16:00:00Z', 'PLANOWANE'),
                (20, 'Assignee Only', 'Las B', '2026-09-02T08:00:00Z', '2026-09-02T16:00:00Z', 'PLANOWANE'),
                (30, 'Self Assigned', 'Las C', '2026-09-03T08:00:00Z', '2026-09-03T16:00:00Z', 'PLANOWANE'),
                (40, 'No Tasks', 'Las D', '2026-09-04T08:00:00Z', '2026-09-04T16:00:00Z', 'PLANOWANE');

            INSERT INTO Zadania (Id, Nazwa, GrzybobranieId, CreatedById, AssignedToId, Status) VALUES
                (100, 'Task With Creator', 10, 1, 2, 'Otwarte'),
                (101, 'Task Assignee Only', 20, NULL, 2, 'Otwarte'),
                (102, 'Task Self Assigned', 30, 3, 3, 'Otwarte');
            """);

        await migrator.MigrateAsync();

        var members = await _context.GrzybobranieMembers.AsNoTracking().ToListAsync();

        var foray10Creator = members.Single(m => m.GrzybobranieId == 10 && m.GrzybiarzId == 1);
        Assert.AreEqual(RolaWGrzybobraniu.Organizator, foray10Creator.Rola);

        var foray10Assignee = members.Single(m => m.GrzybobranieId == 10 && m.GrzybiarzId == 2);
        Assert.AreEqual(RolaWGrzybobraniu.Grzybiarz, foray10Assignee.Rola);

        // Foray 20 had no CreatedById: only assignee (Id=2) is backfilled, with no MIN(Id) fallback organizer.
        var foray20Members = members.Where(m => m.GrzybobranieId == 20).ToList();
        Assert.HasCount(1, foray20Members);
        Assert.AreEqual(2, foray20Members[0].GrzybiarzId);
        Assert.AreEqual(RolaWGrzybobraniu.Grzybiarz, foray20Members[0].Rola);

        // User 3 was both creator and assignee: must remain Organizator.
        var foray30Self = members.Single(m => m.GrzybobranieId == 30 && m.GrzybiarzId == 3);
        Assert.AreEqual(RolaWGrzybobraniu.Organizator, foray30Self.Rola);

        // Foray 40 had no tasks at all: must not receive a random MIN(Id) fallback organizer.
        Assert.IsFalse(members.Any(m => m.GrzybobranieId == 40));

        var repository = new ZadanieRepository(_context);
        var assigneeTasks = await repository.GetAllAsync(new UserContext(2, RolaUzytkownika.Uzytkownik));
        CollectionAssert.AreEquivalent(
            new[] { "Task With Creator", "Task Assignee Only" },
            assigneeTasks.Select(t => t.Nazwa).ToArray());
    }
}
