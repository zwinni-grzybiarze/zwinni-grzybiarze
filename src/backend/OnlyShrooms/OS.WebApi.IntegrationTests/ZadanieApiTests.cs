using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OS.Interfaces.Repositories;
using OS.Model;

namespace OS.WebApi.IntegrationTests;

[TestClass]
public sealed class ZadanieApiTests
{
    private static ApiFactory _factory = null!;
    private ApiFactory.AuthenticatedApiFactory _authenticatedFactory = null!;
    private HttpClient _client = null!;
    private int _defaultCreatorId;

    [ClassInitialize]
    public static void ClassInitialize(TestContext _) => _factory = new ApiFactory();

    [ClassCleanup]
    public static void ClassCleanup() => _factory.Dispose();

    [TestInitialize]
    public async Task Initialize()
    {
        _authenticatedFactory = _factory.CreateAuthenticatedFactory("default@example.test");
        _client = _authenticatedFactory.CreateClient();
        _defaultCreatorId = await CreateGrzybiarzAsync(
            _authenticatedFactory.Services,
            "default@example.test");
    }

    [TestCleanup]
    public void Cleanup()
    {
        _client.Dispose();
        _authenticatedFactory.Dispose();
    }

    private static object ValidRequest(string nazwa = "Podgrzybki", string status = "OTWARTE") => new
    {
        nazwa,
        opis = "Potężny opis zadania",
        status,
    };

    private async Task<JsonElement> CreateAsync(object? request = null)
    {
        var response = await _client.PostAsJsonAsync("/api/zadania", request ?? ValidRequest());
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<int> CreateGrzybobranieAsync(string nazwa)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/grzybobrania",
            new
            {
                nazwa,
                lokalizacja = "Las",
                dataOd = "2026-09-01T08:00:00Z",
                dataDo = "2026-09-01T16:00:00Z",
                status = "PLANOWANE",
            });
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return created.GetProperty("grzybobranieId").GetInt32();
    }

    private async Task<JsonElement> CreateLinkedZadanieAsync(int grzybobranieId)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/zadania",
            new
            {
                nazwa = "Zabrać kosz",
                grzybobranieId,
                status = "OTWARTE",
            });
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<int> CreateGrzybiarzAsync(
        IServiceProvider services,
        string email)
    {
        await using var scope = services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IGrzybiarzRepository>();
        var created = await repository.AddAsync(new Grzybiarz
        {
            Email = email,
            Imie = "Test",
            Nazwisko = "User",
            EmailConfirmed = true,
        });
        return created.Id;
    }

    [TestMethod]
    public async Task Post_CreatesAndReturnsBody()
    {
        var response = await _client.PostAsJsonAsync("/api/zadania", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("zadanieId").GetInt32();
        Assert.IsGreaterThan(0, id);
        Assert.EndsWith($"/api/zadania/{id}", response.Headers.Location!.ToString());
        Assert.AreEqual("Podgrzybki", body.GetProperty("nazwa").GetString());
        Assert.AreEqual("Otwarte", body.GetProperty("status").GetString());
        Assert.AreEqual(_defaultCreatorId, body.GetProperty("createdById").GetInt32());
    }

    [TestMethod]
    public async Task Post_WithoutEmailClaim_ReturnsForbidden()
    {
        using var factory = _factory.CreateAuthenticatedFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/zadania", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task Post_WithEmailWithoutRegisteredProfile_ReturnsForbidden()
    {
        using var factory = _factory.CreateAuthenticatedFactory("unknown@example.test");
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/zadania", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task Post_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.PostAsJsonAsync("/api/zadania", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Put_WithoutAuthentication_ReturnsUnauthorizedAndDoesNotChangeTask()
    {
        var created = await CreateAsync();
        var id = created.GetProperty("zadanieId").GetInt32();
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.PutAsJsonAsync(
            $"/api/zadania/{id}",
            ValidRequest("Nieuprawniona zmiana"));

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        var unchanged = await _client.GetFromJsonAsync<JsonElement>($"/api/zadania/{id}");
        Assert.AreEqual("Podgrzybki", unchanged.GetProperty("nazwa").GetString());
    }

    [TestMethod]
    public async Task Post_CreatesWithoutGrzybobranie()
    {
        var created = await CreateAsync();

        Assert.AreEqual(
            JsonValueKind.Null,
            created.GetProperty("grzybobranieId").ValueKind);
    }

    [TestMethod]
    public async Task Post_WithUnknownGrzybobranieId_Returns400()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/zadania",
            new
            {
                nazwa = "Zadanie z nieznanym grzybobraniem",
                status = "OTWARTE",
                grzybobranieId = int.MaxValue,
            });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Post_WithUnknownAssignedToId_Returns400()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/zadania",
            new
            {
                nazwa = "Zadanie z nieznanym grzybiarzem",
                status = "OTWARTE",
                assignedToId = int.MaxValue,
            });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Post_WithAssignedToId_ReturnsAssignment()
    {
        var assignedToId = await CreateGrzybiarzAsync(
            _authenticatedFactory.Services,
            "assigned-to@example.test");
        var response = await _client.PostAsJsonAsync(
            "/api/zadania",
            new
            {
                nazwa = "Przypisane zadanie",
                status = "OTWARTE",
                assignedToId,
            });

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(assignedToId, created.GetProperty("assignedToId").GetInt32());
    }

    [TestMethod]
    public async Task Post_WithAssignedToIdOutsideGrzybobranie_Returns400()
    {
        var grzybobranieId = await CreateGrzybobranieAsync("Wyprawa bez członka");
        var outsiderId = await CreateGrzybiarzAsync(
            _authenticatedFactory.Services,
            "outsider-assign@example.test");

        var response = await _client.PostAsJsonAsync(
            "/api/zadania",
            new
            {
                nazwa = "Zadanie poza ekipą",
                status = "OTWARTE",
                grzybobranieId,
                assignedToId = outsiderId,
            });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Post_WithAssignedToIdAsGrzybobranieMember_ReturnsAssignment()
    {
        var grzybobranieId = await CreateGrzybobranieAsync("Wyprawa z członkiem");
        var memberId = await CreateGrzybiarzAsync(
            _authenticatedFactory.Services,
            "member-assign@example.test");
        var addMember = await _client.PostAsJsonAsync(
            $"/api/grzybobrania/{grzybobranieId}/members",
            new { grzybiarzId = memberId, rola = "Grzybiarz" });
        Assert.AreEqual(HttpStatusCode.Created, addMember.StatusCode);

        var response = await _client.PostAsJsonAsync(
            "/api/zadania",
            new
            {
                nazwa = "Zadanie dla członka",
                status = "OTWARTE",
                grzybobranieId,
                assignedToId = memberId,
            });

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(memberId, created.GetProperty("assignedToId").GetInt32());
        Assert.AreEqual(grzybobranieId, created.GetProperty("grzybobranieId").GetInt32());
    }

    [TestMethod]
    public async Task Post_WithAuthenticatedUser_SetsCreatedById()
    {
        const string email = "creator@example.test";
        using var factory = _factory.CreateAuthenticatedFactory(email);
        using var client = factory.CreateClient();
        var creatorId = await CreateGrzybiarzAsync(factory.Services, email);

        var response = await client.PostAsJsonAsync("/api/zadania", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(creatorId, created.GetProperty("createdById").GetInt32());
    }

    [TestMethod]
    public async Task GrzybobranieMember_CanCreateEditAndArchiveAnyEventTask()
    {
        var eventId = await CreateGrzybobranieAsync("Wyprawa członka");
        await using var scope = _authenticatedFactory.Services.CreateAsyncScope();
        var events = scope.ServiceProvider.GetRequiredService<IGrzybobranieRepository>();
        var tasks = scope.ServiceProvider.GetRequiredService<IZadanieRepository>();
        var anotherCreatorId = await CreateGrzybiarzAsync(
            _authenticatedFactory.Services,
            $"task-owner-{Guid.NewGuid():N}@example.test");

        Assert.IsTrue(await events.UpdateMemberRoleAsync(
            eventId,
            _defaultCreatorId,
            RolaWGrzybobraniu.Grzybiarz));
        var otherTask = await tasks.AddAsync(new Zadanie
        {
            Nazwa = "Zadanie innego uczestnika",
            Status = ZadanieStatus.Otwarte,
            GrzybobranieId = eventId,
            CreatedById = anotherCreatorId,
        });

        var create = await _client.PostAsJsonAsync(
            "/api/zadania",
            new { nazwa = "Nowe zadanie uczestnika", grzybobranieId = eventId, status = "OTWARTE" });
        Assert.AreEqual(HttpStatusCode.Created, create.StatusCode);

        var edit = await _client.PutAsJsonAsync(
            $"/api/zadania/{otherTask.Id}",
            new { nazwa = "Zmienione przez uczestnika", grzybobranieId = eventId, status = "OTWARTE" });
        Assert.AreEqual(HttpStatusCode.OK, edit.StatusCode);

        var archive = await _client.PutAsJsonAsync(
            $"/api/zadania/{otherTask.Id}",
            new { nazwa = "Zarchiwizowane przez uczestnika", status = "ZARCHIWIZOWANE" });
        Assert.AreEqual(HttpStatusCode.OK, archive.StatusCode);
        var archived = await archive.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Zarchiwizowane", archived.GetProperty("status").GetString());
        Assert.AreEqual(eventId, archived.GetProperty("grzybobranieId").GetInt32());
    }

    [TestMethod]
    public async Task NonMember_CannotCreateTaskInGrzybobranie()
    {
        await using var scope = _authenticatedFactory.Services.CreateAsyncScope();
        var events = scope.ServiceProvider.GetRequiredService<IGrzybobranieRepository>();
        var tasks = scope.ServiceProvider.GetRequiredService<IZadanieRepository>();
        var anotherCreatorId = await CreateGrzybiarzAsync(
            _authenticatedFactory.Services,
            $"non-member-owner-{Guid.NewGuid():N}@example.test");
        var created = await events.AddAsync(new Grzybobranie
        {
            Nazwa = "Niedostępna wyprawa",
            Lokalizacja = "Las",
            DataOd = new DateTime(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc),
            DataDo = new DateTime(2026, 9, 1, 16, 0, 0, DateTimeKind.Utc),
            Status = GrzybobranieStatus.PLANOWANE,
        });
        var eventTask = await tasks.AddAsync(new Zadanie
        {
            Nazwa = "Zadanie uczestnika",
            Status = ZadanieStatus.Otwarte,
            GrzybobranieId = created.Id,
            CreatedById = anotherCreatorId,
        });
        var standaloneTask = await tasks.AddAsync(new Zadanie
        {
            Nazwa = "Zadanie samodzielne",
            Status = ZadanieStatus.Otwarte,
            CreatedById = _defaultCreatorId,
        });

        var response = await _client.PostAsJsonAsync(
            "/api/zadania",
            new { nazwa = "Niedozwolone zadanie", grzybobranieId = created.Id, status = "OTWARTE" });

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);

        var edit = await _client.PutAsJsonAsync(
            $"/api/zadania/{eventTask.Id}",
            new { nazwa = "Niedozwolona zmiana", grzybobranieId = created.Id, status = "OTWARTE" });
        Assert.AreEqual(HttpStatusCode.Forbidden, edit.StatusCode);

        var assign = await _client.PutAsJsonAsync(
            $"/api/zadania/{standaloneTask.Id}",
            new { nazwa = standaloneTask.Nazwa, grzybobranieId = created.Id, status = "OTWARTE" });
        Assert.AreEqual(HttpStatusCode.Forbidden, assign.StatusCode);
    }

    [TestMethod]
    public async Task Put_OwnedTaskByCreator_ReturnsOk()
    {
        const string email = "owner@example.test";
        using var factory = _factory.CreateAuthenticatedFactory(email);
        using var client = factory.CreateClient();
        await CreateGrzybiarzAsync(factory.Services, email);

        var create = await client.PostAsJsonAsync("/api/zadania", ValidRequest());
        Assert.AreEqual(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("zadanieId").GetInt32();

        var update = await client.PutAsJsonAsync(
            $"/api/zadania/{id}",
            ValidRequest("Zmiana właściciela"));

        Assert.AreEqual(HttpStatusCode.OK, update.StatusCode);
    }

    [TestMethod]
    public async Task Put_OwnedTaskByAnotherUser_ReturnsForbiddenAndDoesNotChangeTask()
    {
        const string ownerEmail = "owner-only@example.test";
        const string callerEmail = "other-user@example.test";
        using var factory = _factory.CreateAuthenticatedFactory(callerEmail);
        using var client = factory.CreateClient();
        var ownerId = await CreateGrzybiarzAsync(factory.Services, ownerEmail);
        await CreateGrzybiarzAsync(factory.Services, callerEmail);

        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IZadanieRepository>();
        var task = await repository.AddAsync(new Zadanie
        {
            Nazwa = "Chronione zadanie",
            Status = ZadanieStatus.Otwarte,
            CreatedById = ownerId,
        });

        var update = await client.PutAsJsonAsync(
            $"/api/zadania/{task.Id}",
            ValidRequest("Nieuprawniona zmiana"));

        Assert.AreEqual(HttpStatusCode.Forbidden, update.StatusCode);
        var unchanged = await repository.GetByIdAsync(task.Id);
        Assert.AreEqual("Chronione zadanie", unchanged?.Nazwa);
    }

    [TestMethod]
    public async Task Put_WithoutGrzybobranieId_PreservesExistingLink()
    {
        var grzybobranieId = await CreateGrzybobranieAsync("Wyprawa zachowaj");
        var created = await CreateLinkedZadanieAsync(grzybobranieId);

        var update = await _client.PutAsJsonAsync(
            $"/api/zadania/{created.GetProperty("zadanieId").GetInt32()}",
            new { nazwa = "Zabrać kosz - zmiana", status = "OTWARTE" });
        Assert.AreEqual(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(grzybobranieId, updated.GetProperty("grzybobranieId").GetInt32());
    }

    [TestMethod]
    public async Task Put_WithArchivedStatus_UnlinksExistingGrzybobranie()
    {
        var grzybobranieId = await CreateGrzybobranieAsync("Wyprawa archiwizuj");
        var created = await CreateLinkedZadanieAsync(grzybobranieId);
        var id = created.GetProperty("zadanieId").GetInt32();

        var update = await _client.PutAsJsonAsync(
            $"/api/zadania/{id}",
            new { nazwa = "Zarchiwizowane zadanie", status = "ZARCHIWIZOWANE" });

        Assert.AreEqual(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Zarchiwizowane", updated.GetProperty("status").GetString());
        Assert.AreEqual(grzybobranieId, updated.GetProperty("grzybobranieId").GetInt32());
    }

    [TestMethod]
    public async Task Put_WithNullGrzybobranieId_UnlinksTask()
    {
        var grzybobranieId = await CreateGrzybobranieAsync("Wyprawa odłącz");
        var created = await CreateLinkedZadanieAsync(grzybobranieId);

        var update = await _client.PutAsJsonAsync(
            $"/api/zadania/{created.GetProperty("zadanieId").GetInt32()}",
            new { nazwa = "Zabrać kosz", status = "OTWARTE", grzybobranieId = (int?)null });
        Assert.AreEqual(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(JsonValueKind.Null, updated.GetProperty("grzybobranieId").ValueKind);
    }

    [TestMethod]
    public async Task Put_WithoutAssignedToId_PreservesExistingAssignment()
    {
        var assignedToId = await CreateGrzybiarzAsync(
            _authenticatedFactory.Services,
            "preserve-assignment@example.test");
        var created = await _client.PostAsJsonAsync(
            "/api/zadania",
            new { nazwa = "Przypisane zadanie", status = "OTWARTE", assignedToId });
        var createdBody = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdBody.GetProperty("zadanieId").GetInt32();

        var update = await _client.PutAsJsonAsync(
            $"/api/zadania/{id}",
            new { nazwa = "Zmienione zadanie", status = "OTWARTE" });

        Assert.AreEqual(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(assignedToId, updated.GetProperty("assignedToId").GetInt32());
    }

    [TestMethod]
    public async Task Put_WithNullAssignedToId_ClearsAssignment()
    {
        var assignedToId = await CreateGrzybiarzAsync(
            _authenticatedFactory.Services,
            "clear-assignment@example.test");
        var created = await _client.PostAsJsonAsync(
            "/api/zadania",
            new { nazwa = "Przypisane zadanie", status = "OTWARTE", assignedToId });
        var createdBody = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdBody.GetProperty("zadanieId").GetInt32();

        var update = await _client.PutAsJsonAsync(
            $"/api/zadania/{id}",
            new { nazwa = "Odłączone zadanie", status = "OTWARTE", assignedToId = (int?)null });

        Assert.AreEqual(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(JsonValueKind.Null, updated.GetProperty("assignedToId").ValueKind);
    }

    [TestMethod]
    public async Task Put_WithUnknownAssignedToId_Returns400AndPreservesAssignment()
    {
        var assignedToId = await CreateGrzybiarzAsync(
            _authenticatedFactory.Services,
            "invalid-assignment@example.test");
        var created = await _client.PostAsJsonAsync(
            "/api/zadania",
            new { nazwa = "Przypisane zadanie", status = "OTWARTE", assignedToId });
        var createdBody = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdBody.GetProperty("zadanieId").GetInt32();

        var update = await _client.PutAsJsonAsync(
            $"/api/zadania/{id}",
            new
            {
                nazwa = "Błędna zmiana",
                status = "OTWARTE",
                assignedToId = int.MaxValue,
            });

        Assert.AreEqual(HttpStatusCode.BadRequest, update.StatusCode);
        var unchanged = await _client.GetFromJsonAsync<JsonElement>($"/api/zadania/{id}");
        Assert.AreEqual(assignedToId, unchanged.GetProperty("assignedToId").GetInt32());
    }

    [TestMethod]
    public async Task Put_WithGrzybobranieId_ChangesLink()
    {
        var originalId = await CreateGrzybobranieAsync("Wyprawa początkowa");
        var targetId = await CreateGrzybobranieAsync("Wyprawa docelowa");
        var created = await CreateLinkedZadanieAsync(originalId);

        var update = await _client.PutAsJsonAsync(
            $"/api/zadania/{created.GetProperty("zadanieId").GetInt32()}",
            new { nazwa = "Zabrać kosz", status = "OTWARTE", grzybobranieId = targetId });
        Assert.AreEqual(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(targetId, updated.GetProperty("grzybobranieId").GetInt32());
    }

    [TestMethod]
    public async Task Put_WithUnknownGrzybobranieId_Returns400AndKeepsExistingLink()
    {
        var originalId = await CreateGrzybobranieAsync("Wyprawa zachowaj po błędzie");
        var created = await CreateLinkedZadanieAsync(originalId);

        var update = await _client.PutAsJsonAsync(
            $"/api/zadania/{created.GetProperty("zadanieId").GetInt32()}",
            new
            {
                nazwa = "Zabrać kosz",
                status = "OTWARTE",
                grzybobranieId = int.MaxValue,
            });

        Assert.AreEqual(HttpStatusCode.BadRequest, update.StatusCode);

        var unchanged = await _client.GetFromJsonAsync<JsonElement>(
            $"/api/zadania/{created.GetProperty("zadanieId").GetInt32()}");
        Assert.AreEqual(originalId, unchanged.GetProperty("grzybobranieId").GetInt32());
    }

    [TestMethod]
    public async Task Get_ReturnsCreatedItem()
    {
        var created = await CreateAsync();
        var id = created.GetProperty("zadanieId").GetInt32();

        var item = await _client.GetFromJsonAsync<JsonElement>($"/api/zadania/{id}");

        Assert.AreEqual("Potężny opis zadania", item.GetProperty("opis").GetString());
    }

    [TestMethod]
    public async Task Get_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.GetAsync("/api/zadania");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task GetById_WithoutAuthentication_ReturnsUnauthorized()
    {
        var created = await CreateAsync();
        var id = created.GetProperty("zadanieId").GetInt32();
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.GetAsync($"/api/zadania/{id}");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task GetAll_ReturnsPlainArrayContainingCreatedItem()
    {
        var created = await CreateAsync(ValidRequest("Lista"));
        var id = created.GetProperty("zadanieId").GetInt32();

        var list = await _client.GetFromJsonAsync<JsonElement>("/api/zadania");

        Assert.AreEqual(JsonValueKind.Array, list.ValueKind);
        Assert.IsTrue(list.EnumerateArray().Any(i => i.GetProperty("zadanieId").GetInt32() == id));
    }

    [TestMethod]
    public async Task Get_FiltersByCreatorAndAssigneeFromAuthenticatedUser()
    {
        var otherUserId = await CreateGrzybiarzAsync(
            _authenticatedFactory.Services,
            "other-task-user@example.test");
        await using var scope = _authenticatedFactory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IZadanieRepository>();

        await repository.AddAsync(new Zadanie
        {
            Nazwa = "Utworzone przeze mnie",
            CreatedById = _defaultCreatorId,
            Status = ZadanieStatus.Otwarte,
        });
        await repository.AddAsync(new Zadanie
        {
            Nazwa = "Przypisane do mnie",
            CreatedById = otherUserId,
            AssignedToId = _defaultCreatorId,
            Status = ZadanieStatus.Otwarte,
        });
        await repository.AddAsync(new Zadanie
        {
            Nazwa = "Cudze zadanie",
            CreatedById = otherUserId,
            AssignedToId = otherUserId,
            Status = ZadanieStatus.Otwarte,
        });

        var assignedOnly = await _client.GetFromJsonAsync<JsonElement>(
            "/api/zadania?assignedToMe=true&createdByMe=false");
        var createdOnly = await _client.GetFromJsonAsync<JsonElement>(
            "/api/zadania?assignedToMe=false&createdByMe=true");
        var both = await _client.GetFromJsonAsync<JsonElement>("/api/zadania");

        CollectionAssert.AreEqual(
            new[] { "Przypisane do mnie" },
            assignedOnly.EnumerateArray()
                .Select(task => task.GetProperty("nazwa").GetString())
                .ToArray());
        CollectionAssert.AreEqual(
            new[] { "Utworzone przeze mnie" },
            createdOnly.EnumerateArray()
                .Select(task => task.GetProperty("nazwa").GetString())
                .ToArray());
        CollectionAssert.AreEquivalent(
            new[] { "Utworzone przeze mnie", "Przypisane do mnie" },
            both.EnumerateArray()
                .Select(task => task.GetProperty("nazwa").GetString())
                .ToArray());
    }

    [TestMethod]
    public async Task Get_WithEmailWithoutRegisteredProfile_ReturnsForbidden()
    {
        using var factory = _factory.CreateAuthenticatedFactory("unknown-get@example.test");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/zadania");

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task Get_UnknownId_Returns404()
    {
        var response = await _client.GetAsync("/api/zadania/999999");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Put_UpdatesItem()
    {
        var created = await CreateAsync();
        var id = created.GetProperty("zadanieId").GetInt32();

        var response = await _client.PutAsJsonAsync($"/api/zadania/{id}", ValidRequest("Zmieniony", "ZAMKNIĘTE"));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var item = await _client.GetFromJsonAsync<JsonElement>($"/api/zadania/{id}");
        Assert.AreEqual("Zmieniony", item.GetProperty("nazwa").GetString());
        Assert.AreEqual("Zamknięte", item.GetProperty("status").GetString());
    }

    [TestMethod]
    public async Task Put_UnknownId_Returns404()
    {
        var response = await _client.PutAsJsonAsync("/api/zadania/999999", ValidRequest());

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Post_MissingNazwa_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/zadania", new
        {
        });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    [DataRow("Otwarte")]
    [DataRow("Zamknięte")]
    [DataRow("Zarchiwizowane")]
    public async Task Status_RoundTripsAsUpperSnakeCase(string status)
    {
        var created = await CreateAsync(ValidRequest(status: status));

        Assert.AreEqual(status, created.GetProperty("status").GetString());
    }

    [TestMethod]
    public async Task Delete_IsNotSupported()
    {
        var created = await CreateAsync();
        var id = created.GetProperty("zadanieId").GetInt32();

        var response = await _client.DeleteAsync($"/api/zadania/{id}");

        Assert.AreEqual(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }
}
