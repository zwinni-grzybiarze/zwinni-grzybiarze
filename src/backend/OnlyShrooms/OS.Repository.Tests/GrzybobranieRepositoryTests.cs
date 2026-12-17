using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OS.Entities;
using OS.Model;
using OS.Repository.Repositories;
using GrzybobranieStatus = OS.Model.GrzybobranieStatus;
using RolaUzytkownika = OS.Model.RolaUzytkownika;
using RolaWGrzybobraniu = OS.Model.RolaWGrzybobraniu;

namespace OS.Repository.Tests;

[TestClass]
public sealed class GrzybobranieRepositoryTests
{
    private SqliteConnection _connection = null!;
    private OsDbContext _context = null!;
    private GrzybobranieRepository _repository = null!;
    private readonly UserContext _caller = new(1, RolaUzytkownika.Uzytkownik);

    [TestInitialize]
    public async Task Initialize()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<OsDbContext>().UseSqlite(_connection).Options;
        _context = new OsDbContext(options);
        await _context.Database.MigrateAsync();

        _repository = new GrzybobranieRepository(_context);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        await _context.DisposeAsync();
        await _connection.DisposeAsync();
    }

  private static Grzybobranie Create(string nazwa = "Borowiki", GrzybobranieStatus status = GrzybobranieStatus.PLANOWANE) => new()
    {
        Nazwa = nazwa,
        Opis = "Opis grzybobrania",
        Lokalizacja = "Las pod Krakowem",
        DataOd = new DateTime(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc),
        DataDo = new DateTime(2026, 9, 1, 16, 30, 0, DateTimeKind.Utc),
        Status = status,
    };

    [TestMethod]
    public async Task AddAsync_AssignsIdAndPersistsAllFields()
    {
        var added = await _repository.AddAsync(Create());

        Assert.IsGreaterThan(0, added.Id);

        var loaded = await _repository.GetByIdAsync(added.Id);
        Assert.IsNotNull(loaded);
        Assert.AreEqual("Borowiki", loaded.Nazwa);
        Assert.AreEqual("Opis grzybobrania", loaded.Opis);
        Assert.AreEqual("Las pod Krakowem", loaded.Lokalizacja);
        Assert.AreEqual(new DateTime(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc), loaded.DataOd);
        Assert.AreEqual(new DateTime(2026, 9, 1, 16, 30, 0, DateTimeKind.Utc), loaded.DataDo);
        Assert.AreEqual(GrzybobranieStatus.PLANOWANE, loaded.Status);
    }

    [TestMethod]
    public async Task GetByIdAsync_ReturnsDatesAsUtc()
    {
        var added = await _repository.AddAsync(Create());

        var loaded = await _repository.GetByIdAsync(added.Id);

        Assert.IsNotNull(loaded);
        Assert.AreEqual(DateTimeKind.Utc, loaded.DataOd.Kind);
        Assert.AreEqual(DateTimeKind.Utc, loaded.DataDo.Kind);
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
        var all = await _repository.GetAllAsync(new UserContext(1, RolaUzytkownika.Admin));

        CollectionAssert.AreEquivalent(new[] { "Pierwsze", "Drugie" }, all.Select(g => g.Nazwa).ToArray());
    }

    [TestMethod]
    public async Task UpdateAsync_ChangesFieldsAndKeepsId()
    {
        var added = await _repository.AddAsync(Create());

        added.Nazwa = "Zmienione";
        added.Opis = null;
        added.Status = GrzybobranieStatus.W_TOKU;
        added.DataDo = new DateTime(2026, 9, 2, 12, 0, 0, DateTimeKind.Utc);
        var updated = await _repository.UpdateAsync(added);

        Assert.IsNotNull(updated);
        Assert.AreEqual(added.Id, updated.Id);

        var loaded = await _repository.GetByIdAsync(added.Id);
        Assert.IsNotNull(loaded);
        Assert.AreEqual("Zmienione", loaded.Nazwa);
        Assert.IsNull(loaded.Opis);
        Assert.AreEqual(GrzybobranieStatus.W_TOKU, loaded.Status);
        Assert.AreEqual(new DateTime(2026, 9, 2, 12, 0, 0, DateTimeKind.Utc), loaded.DataDo);
    }

    [TestMethod]
    public async Task UpdateAsync_UnknownId_ReturnsNull()
    {
        var missing = Create();
        missing.Id = 12345;

        Assert.IsNull(await _repository.UpdateAsync(missing));
    }

    [TestMethod]
    public async Task Status_IsStoredAsReadableText()
    {
        var added = await _repository.AddAsync(Create(status: GrzybobranieStatus.ZAKONCZONE));

        await using var command = _connection.CreateCommand();
        command.CommandText = "SELECT Status FROM Grzybobrania WHERE Id = $id";
        command.Parameters.AddWithValue("$id", added.Id);

        Assert.AreEqual(GrzybobranieStatus.ZAKONCZONE.ToString(), (string?)await command.ExecuteScalarAsync());
    }

    private async Task<int> SeedUserAsync(OsDbContext context, string email)
    {
        var user = new GrzybiarzEntity
        {
            Email = email,
            Imie = "Jan",
            Nazwisko = "Kowalski",
            EmailConfirmed = true,
        };
        context.Grzybiarze.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    [TestMethod]
    public async Task UpdateMemberRoleIfNotLastOrganizerAsync_LastOrganizer_ReturnsLastOrganizerAndPreservesRole()
    {
        var grzybobranie = await _repository.AddAsync(Create());
        var userId = await SeedUserAsync(_context, "org1@example.test");
        await _repository.AddMemberAsync(grzybobranie.Id, userId, RolaWGrzybobraniu.Organizator);

        var result = await _repository.UpdateMemberRoleIfNotLastOrganizerAsync(
            grzybobranie.Id,
            userId,
            RolaWGrzybobraniu.Grzybiarz);

        Assert.AreEqual(MemberMutationResult.LastOrganizer, result);
        Assert.IsTrue(await _repository.IsOrganizerAsync(grzybobranie.Id, userId));
        Assert.AreEqual(1, await _repository.CountOrganizersAsync(grzybobranie.Id));
    }

    [TestMethod]
    public async Task UpdateMemberRoleIfNotLastOrganizerAsync_TwoOrganizers_DemotesOneAndLeavesOne()
    {
        var grzybobranie = await _repository.AddAsync(Create());
        var org1 = await SeedUserAsync(_context, "org1@example.test");
        var org2 = await SeedUserAsync(_context, "org2@example.test");
        await _repository.AddMemberAsync(grzybobranie.Id, org1, RolaWGrzybobraniu.Organizator);
        await _repository.AddMemberAsync(grzybobranie.Id, org2, RolaWGrzybobraniu.Organizator);

        var result = await _repository.UpdateMemberRoleIfNotLastOrganizerAsync(
            grzybobranie.Id,
            org1,
            RolaWGrzybobraniu.Grzybiarz);

        Assert.AreEqual(MemberMutationResult.Success, result);
        Assert.IsFalse(await _repository.IsOrganizerAsync(grzybobranie.Id, org1));
        Assert.IsTrue(await _repository.IsOrganizerAsync(grzybobranie.Id, org2));
        Assert.AreEqual(1, await _repository.CountOrganizersAsync(grzybobranie.Id));
    }

    [TestMethod]
    public async Task UpdateMemberRoleIfNotLastOrganizerAsync_PromoteGrzybiarzAndMissingMember_ReturnsExpectedResults()
    {
        var grzybobranie = await _repository.AddAsync(Create());
        var memberId = await SeedUserAsync(_context, "member@example.test");
        await _repository.AddMemberAsync(grzybobranie.Id, memberId, RolaWGrzybobraniu.Grzybiarz);

        var promoted = await _repository.UpdateMemberRoleIfNotLastOrganizerAsync(
            grzybobranie.Id,
            memberId,
            RolaWGrzybobraniu.Organizator);
        var missing = await _repository.UpdateMemberRoleIfNotLastOrganizerAsync(
            grzybobranie.Id,
            99999,
            RolaWGrzybobraniu.Grzybiarz);

        Assert.AreEqual(MemberMutationResult.Success, promoted);
        Assert.IsTrue(await _repository.IsOrganizerAsync(grzybobranie.Id, memberId));
        Assert.AreEqual(MemberMutationResult.NotFound, missing);
    }

    [TestMethod]
    public async Task RemoveMemberIfNotLastOrganizerAsync_RespectsLastOrganizerNonOrganizerAndMissing()
    {
        var grzybobranie = await _repository.AddAsync(Create());
        var orgId = await SeedUserAsync(_context, "org@example.test");
        var memberId = await SeedUserAsync(_context, "member@example.test");
        await _repository.AddMemberAsync(grzybobranie.Id, orgId, RolaWGrzybobraniu.Organizator);
        await _repository.AddMemberAsync(grzybobranie.Id, memberId, RolaWGrzybobraniu.Grzybiarz);

        Assert.AreEqual(
            MemberMutationResult.Success,
            await _repository.RemoveMemberIfNotLastOrganizerAsync(grzybobranie.Id, memberId));
        Assert.IsFalse(await _repository.IsMemberAsync(grzybobranie.Id, memberId));

        Assert.AreEqual(
            MemberMutationResult.LastOrganizer,
            await _repository.RemoveMemberIfNotLastOrganizerAsync(grzybobranie.Id, orgId));
        Assert.IsTrue(await _repository.IsOrganizerAsync(grzybobranie.Id, orgId));

        Assert.AreEqual(
            MemberMutationResult.NotFound,
            await _repository.RemoveMemberIfNotLastOrganizerAsync(grzybobranie.Id, 99999));
    }

    [TestMethod]
    public async Task ConcurrentDemoteAndRemove_WhenTwoOrganizers_NeverLeavesZeroOrganizers()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"os-last-org-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath};Default Timeout=30";

        try
        {
            var options = new DbContextOptionsBuilder<OsDbContext>().UseSqlite(connectionString).Options;
            int eventId;
            int org1;
            int org2;

            await using (var setupContext = new OsDbContext(options))
            {
                await setupContext.Database.MigrateAsync();
                var setupRepo = new GrzybobranieRepository(setupContext);
                var created = await setupRepo.AddAsync(Create());
                eventId = created.Id;
                org1 = await SeedUserAsync(setupContext, "concurrent1@example.test");
                org2 = await SeedUserAsync(setupContext, "concurrent2@example.test");
                await setupRepo.AddMemberAsync(eventId, org1, RolaWGrzybobraniu.Organizator);
                await setupRepo.AddMemberAsync(eventId, org2, RolaWGrzybobraniu.Organizator);
            }

            using var barrier = new Barrier(2);
            var task1 = Task.Run(async () =>
            {
                await using var ctx = new OsDbContext(options);
                var repo = new GrzybobranieRepository(ctx);
                barrier.SignalAndWait();
                return await repo.UpdateMemberRoleIfNotLastOrganizerAsync(eventId, org1, RolaWGrzybobraniu.Grzybiarz);
            });
            var task2 = Task.Run(async () =>
            {
                await using var ctx = new OsDbContext(options);
                var repo = new GrzybobranieRepository(ctx);
                barrier.SignalAndWait();
                return await repo.RemoveMemberIfNotLastOrganizerAsync(eventId, org2);
            });

            var results = await Task.WhenAll(task1, task2);

            Assert.AreEqual(1, results.Count(r => r == MemberMutationResult.Success));
            Assert.AreEqual(1, results.Count(r => r == MemberMutationResult.LastOrganizer));

            await using var verifyContext = new OsDbContext(options);
            var verifyRepo = new GrzybobranieRepository(verifyContext);
            Assert.AreEqual(1, await verifyRepo.CountOrganizersAsync(eventId));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                var path = dbPath + suffix;
                if (File.Exists(path))
                    File.Delete(path);
            }
        }
    }
}
