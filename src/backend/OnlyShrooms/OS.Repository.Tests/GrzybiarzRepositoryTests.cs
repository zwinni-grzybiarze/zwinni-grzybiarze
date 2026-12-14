using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OS.Interfaces.Repositories;
using OS.Model;
using OS.Repository.Repositories;
using EntityEventRole = OS.Entities.RolaWGrzybobraniu;
using GrzybobranieEntity = OS.Entities.GrzybobranieEntity;
using GrzybobranieMemberEntity = OS.Entities.GrzybobranieMemberEntity;
using GrzybobranieStatusEntity = OS.Entities.GrzybobranieStatus;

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

    [TestMethod]
    public async Task DeleteAsync_UnknownId_ReturnsNotFound()
    {
        var result = await _repository.DeleteAsync(999);

        Assert.AreEqual(DeleteGrzybiarzResult.NotFound, result);
    }

    private async Task<int> SeedForayWithMembersAsync(
        params (int GrzybiarzId, EntityEventRole Role)[] members)
    {
        var foray = new GrzybobranieEntity
        {
            Nazwa = "Wyprawa",
            Lokalizacja = "Las",
            DataOd = DateTime.UtcNow,
            DataDo = DateTime.UtcNow.AddHours(4),
            Status = GrzybobranieStatusEntity.PLANOWANE,
        };
        _context.Grzybobrania.Add(foray);
        await _context.SaveChangesAsync();

        _context.GrzybobranieMembers.AddRange(members.Select(m => new GrzybobranieMemberEntity
        {
            GrzybobranieId = foray.Id,
            GrzybiarzId = m.GrzybiarzId,
            Rola = m.Role,
            JoinedAtUtc = DateTime.UtcNow,
        }));
        await _context.SaveChangesAsync();
        return foray.Id;
    }

    [TestMethod]
    public async Task DeleteAsync_SoleOrganizer_ReturnsSoleOrganizerAndPreservesUserAndMembership()
    {
        var soleOrganizer = await _repository.AddAsync(Create());
        var otherUser = await _repository.AddAsync(new Grzybiarz { Email = "other@com.com", Imie = "Jan", Nazwisko = "Nowak" });
        var forayId = await SeedForayWithMembersAsync(
            (soleOrganizer.Id, EntityEventRole.Organizator),
            (otherUser.Id, EntityEventRole.Grzybiarz));

        var result = await _repository.DeleteAsync(soleOrganizer.Id);

        Assert.AreEqual(DeleteGrzybiarzResult.SoleOrganizer, result);
        Assert.IsNotNull(await _repository.GetByIdAnyStatusAsync(soleOrganizer.Id));
        Assert.IsTrue(await _context.GrzybobranieMembers.AnyAsync(
            m => m.GrzybobranieId == forayId && m.GrzybiarzId == soleOrganizer.Id));
    }

    [TestMethod]
    public async Task DeleteAsync_CoOrganizer_DeletesUserAndKeepsRemainingOrganizer()
    {
        var target = await _repository.AddAsync(Create());
        var coOrganizer = await _repository.AddAsync(new Grzybiarz { Email = "co@com.com", Imie = "Jan", Nazwisko = "Nowak" });
        var forayId = await SeedForayWithMembersAsync(
            (target.Id, EntityEventRole.Organizator),
            (coOrganizer.Id, EntityEventRole.Organizator));

        var result = await _repository.DeleteAsync(target.Id);

        Assert.AreEqual(DeleteGrzybiarzResult.Deleted, result);
        Assert.IsNull(await _repository.GetByIdAnyStatusAsync(target.Id));
        Assert.IsFalse(await _context.GrzybobranieMembers.AnyAsync(
            m => m.GrzybobranieId == forayId && m.GrzybiarzId == target.Id));
        Assert.IsTrue(await _context.GrzybobranieMembers.AnyAsync(
            m => m.GrzybobranieId == forayId && m.GrzybiarzId == coOrganizer.Id));
    }

    [TestMethod]
    public async Task DeleteAsync_RegularMember_DeletesUserAndCascadesMembership()
    {
        var organizer = await _repository.AddAsync(Create());
        var member = await _repository.AddAsync(new Grzybiarz { Email = "member@com.com", Imie = "Jan", Nazwisko = "Nowak" });
        var forayId = await SeedForayWithMembersAsync(
            (organizer.Id, EntityEventRole.Organizator),
            (member.Id, EntityEventRole.Grzybiarz));

        var result = await _repository.DeleteAsync(member.Id);

        Assert.AreEqual(DeleteGrzybiarzResult.Deleted, result);
        Assert.IsNull(await _repository.GetByIdAnyStatusAsync(member.Id));
        Assert.IsFalse(await _context.GrzybobranieMembers.AnyAsync(
            m => m.GrzybobranieId == forayId && m.GrzybiarzId == member.Id));
    }

    [TestMethod]
    public async Task UpdateRoleIfNotLastAdminAsync_LastConfirmedAdmin_ReturnsLastAdminAndPreservesRole()
    {
        var soleAdmin = await _repository.AddAsync(new Grzybiarz
        {
            Email = "admin1@com.com",
            Imie = "Jan",
            Nazwisko = "Admin",
            EmailConfirmed = true,
            Rola = RolaUzytkownika.Admin,
        });
        await _repository.AddAsync(new Grzybiarz
        {
            Email = "unconfirmed-admin@com.com",
            Imie = "Niepotwierdzony",
            Nazwisko = "Admin",
            EmailConfirmed = false,
            Rola = RolaUzytkownika.Admin,
        });

        var (result, updated) = await _repository.UpdateRoleIfNotLastAdminAsync(soleAdmin.Id, RolaUzytkownika.Uzytkownik);

        Assert.AreEqual(UpdateGrzybiarzRoleResult.LastAdmin, result);
        Assert.IsNull(updated);
        var persisted = await _repository.GetByIdAnyStatusAsync(soleAdmin.Id);
        Assert.IsNotNull(persisted);
        Assert.AreEqual(RolaUzytkownika.Admin, persisted.Rola);
    }

    [TestMethod]
    public async Task UpdateRoleIfNotLastAdminAsync_TwoConfirmedAdmins_DemotesOneAndLeavesOne()
    {
        var admin1 = await _repository.AddAsync(new Grzybiarz
        {
            Email = "admin1@com.com",
            Imie = "Jan",
            Nazwisko = "Pierwszy",
            EmailConfirmed = true,
            Rola = RolaUzytkownika.Admin,
        });
        var admin2 = await _repository.AddAsync(new Grzybiarz
        {
            Email = "admin2@com.com",
            Imie = "Anna",
            Nazwisko = "Druga",
            EmailConfirmed = true,
            Rola = RolaUzytkownika.Admin,
        });

        var (result, updated) = await _repository.UpdateRoleIfNotLastAdminAsync(admin1.Id, RolaUzytkownika.Uzytkownik);

        Assert.AreEqual(UpdateGrzybiarzRoleResult.Updated, result);
        Assert.IsNotNull(updated);
        Assert.AreEqual(RolaUzytkownika.Uzytkownik, updated.Rola);

        var remaining = await _repository.GetByIdAnyStatusAsync(admin2.Id);
        Assert.IsNotNull(remaining);
        Assert.AreEqual(RolaUzytkownika.Admin, remaining.Rola);
    }

    [TestMethod]
    public async Task UpdateRoleIfNotLastAdminAsync_PromoteRegularUserAndMissingUser_ReturnsExpectedResults()
    {
        var regular = await _repository.AddAsync(new Grzybiarz
        {
            Email = "user@com.com",
            Imie = "Jan",
            Nazwisko = "Kowalski",
            EmailConfirmed = true,
            Rola = RolaUzytkownika.Uzytkownik,
        });

        var (promotedResult, promotedUser) = await _repository.UpdateRoleIfNotLastAdminAsync(regular.Id, RolaUzytkownika.Admin);
        var (missingResult, missingUser) = await _repository.UpdateRoleIfNotLastAdminAsync(99999, RolaUzytkownika.Uzytkownik);

        Assert.AreEqual(UpdateGrzybiarzRoleResult.Updated, promotedResult);
        Assert.IsNotNull(promotedUser);
        Assert.AreEqual(RolaUzytkownika.Admin, promotedUser.Rola);
        Assert.AreEqual(UpdateGrzybiarzRoleResult.NotFound, missingResult);
        Assert.IsNull(missingUser);
    }

    [TestMethod]
    public async Task UpdateRoleIfNotLastAdminAsync_ConcurrentDemotions_WhenTwoAdmins_NeverLeavesZeroAdmins()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"os-last-admin-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath};Default Timeout=30";

        try
        {
            var options = new DbContextOptionsBuilder<OsDbContext>().UseSqlite(connectionString).Options;
            int admin1Id;
            int admin2Id;

            await using (var setupContext = new OsDbContext(options))
            {
                await setupContext.Database.MigrateAsync();
                var setupRepo = new GrzybiarzRepository(setupContext);
                var admin1 = await setupRepo.AddAsync(new Grzybiarz
                {
                    Email = "concurrent-admin1@com.com",
                    Imie = "Admin",
                    Nazwisko = "Jeden",
                    EmailConfirmed = true,
                    Rola = RolaUzytkownika.Admin,
                });
                var admin2 = await setupRepo.AddAsync(new Grzybiarz
                {
                    Email = "concurrent-admin2@com.com",
                    Imie = "Admin",
                    Nazwisko = "Dwa",
                    EmailConfirmed = true,
                    Rola = RolaUzytkownika.Admin,
                });
                admin1Id = admin1.Id;
                admin2Id = admin2.Id;
            }

            using var barrier = new Barrier(2);
            var task1 = Task.Run(async () =>
            {
                await using var ctx = new OsDbContext(options);
                var repo = new GrzybiarzRepository(ctx);
                barrier.SignalAndWait();
                return (await repo.UpdateRoleIfNotLastAdminAsync(admin1Id, RolaUzytkownika.Uzytkownik)).Result;
            });
            var task2 = Task.Run(async () =>
            {
                await using var ctx = new OsDbContext(options);
                var repo = new GrzybiarzRepository(ctx);
                barrier.SignalAndWait();
                return (await repo.UpdateRoleIfNotLastAdminAsync(admin2Id, RolaUzytkownika.Uzytkownik)).Result;
            });

            var results = await Task.WhenAll(task1, task2);

            Assert.AreEqual(1, results.Count(r => r == UpdateGrzybiarzRoleResult.Updated));
            Assert.AreEqual(1, results.Count(r => r == UpdateGrzybiarzRoleResult.LastAdmin));

            await using var verifyContext = new OsDbContext(options);
            var remainingAdmins = await verifyContext.Grzybiarze.CountAsync(
                u => u.EmailConfirmed && u.Rola == Entities.RolaUzytkownika.Admin);
            Assert.AreEqual(1, remainingAdmins);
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
