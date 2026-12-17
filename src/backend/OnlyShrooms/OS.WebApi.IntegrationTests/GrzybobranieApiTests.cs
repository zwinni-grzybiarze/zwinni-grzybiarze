using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OS.Model;
using OS.WebApiDto;

namespace OS.WebApi.IntegrationTests;

[TestClass]
public sealed class GrzybobranieApiTests
{
    private static ApiFactory _factory = null!;
    private HttpClient _client = null!;

    [ClassInitialize]
    public static void ClassInitialize(TestContext _) => _factory = new ApiFactory();

    [ClassCleanup]
    public static void ClassCleanup() => _factory.Dispose();

    [TestInitialize]
    public async Task Initialize()
    {
        var (client, _, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Uzytkownik);
        _client = client;
    }

    [TestCleanup]
    public void Cleanup() => _client.Dispose();

    private static object ValidRequest(
        string nazwa = "Borowiki",
        GrzybobranieStatusDto status = GrzybobranieStatusDto.PLANOWANE) => new
    {
        nazwa,
        opis = "Duży opis grzybobrania",
        lokalizacja = "Las pod Krakowem",
        dataOd = "2026-09-01T08:00:00Z",
        dataDo = "2026-09-01T16:00:00Z",
        status = status.ToString(),
    };

    private async Task<JsonElement> CreateAsync(object? request = null)
    {
        var response = await _client.PostAsJsonAsync("/api/grzybobrania", request ?? ValidRequest());
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [TestMethod]
    public async Task Post_CreatesAndReturnsLocationAndBody()
    {
        var response = await _client.PostAsJsonAsync("/api/grzybobrania", ValidRequest());

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("grzybobranieId").GetInt32();
        Assert.IsGreaterThan(0, id);
        Assert.EndsWith($"/api/grzybobrania/{id}", response.Headers.Location!.ToString());
        Assert.AreEqual("Borowiki", body.GetProperty("nazwa").GetString());
        Assert.AreEqual(GrzybobranieStatusDto.PLANOWANE.ToString(), body.GetProperty("status").GetString());
        Assert.AreEqual("2026-09-01T08:00:00Z", body.GetProperty("dataOd").GetString());
    }

    [TestMethod]
    public async Task Cors_PreflightAllowsLocalFrontendWithJsonAndAuthorizationHeaders()
    {
        const string origin = "http://localhost:58962";
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/grzybobrania");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        using var response = await _client.SendAsync(request);

        Assert.IsTrue(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins));
        Assert.AreEqual(origin, origins!.Single());
        Assert.IsTrue(response.Headers.TryGetValues("Access-Control-Allow-Headers", out var headers));
        StringAssert.Contains(string.Join(",", headers!), "authorization");
        StringAssert.Contains(string.Join(",", headers!), "content-type");
    }

    [TestMethod]
    public async Task Cors_PreflightDoesNotAllowNonLocalOrigin()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/grzybobrania");
        request.Headers.Add("Origin", "https://example.com");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        using var response = await _client.SendAsync(request);

        Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [TestMethod]
    public async Task Get_ReturnsCreatedItem()
    {
        var created = await CreateAsync();
        var id = created.GetProperty("grzybobranieId").GetInt32();

        var item = await _client.GetFromJsonAsync<JsonElement>($"/api/grzybobrania/{id}");

        Assert.AreEqual("Las pod Krakowem", item.GetProperty("lokalizacja").GetString());
        Assert.AreEqual("Duży opis grzybobrania", item.GetProperty("opis").GetString());
    }

    [TestMethod]
    public async Task GetMembers_ReturnsOrganizerRoleFromMembership()
    {
        var (organizerClient, organizer, _) = await _factory.CreateJwtClientAsync(
            email: $"organizer-{Guid.NewGuid():N}@example.test");
        using (organizerClient)
        {
            var create = await organizerClient.PostAsJsonAsync(
                "/api/grzybobrania",
                ValidRequest("Wyprawa organizatora"));
            Assert.AreEqual(HttpStatusCode.Created, create.StatusCode);
            var created = await create.Content.ReadFromJsonAsync<JsonElement>();
            var id = created.GetProperty("grzybobranieId").GetInt32();

            var members = await organizerClient.GetFromJsonAsync<JsonElement>(
                $"/api/grzybobrania/{id}/members");

            var membership = members.EnumerateArray().Single();
            Assert.AreEqual(organizer.Id, membership.GetProperty("grzybiarzId").GetInt32());
            Assert.AreEqual("Organizator", membership.GetProperty("rola").GetString());
        }
    }

    [TestMethod]
    public async Task GetMembers_ReturnsRegularMemberRoleFromMembership()
    {
        var (organizerClient, _, _) = await _factory.CreateJwtClientAsync(
            email: $"organizer-{Guid.NewGuid():N}@example.test");
        var (memberClient, member, _) = await _factory.CreateJwtClientAsync(
            email: $"member-{Guid.NewGuid():N}@example.test");
        using (organizerClient)
        using (memberClient)
        {
            var create = await organizerClient.PostAsJsonAsync(
                "/api/grzybobrania",
                ValidRequest("Wyprawa członka"));
            var created = await create.Content.ReadFromJsonAsync<JsonElement>();
            var id = created.GetProperty("grzybobranieId").GetInt32();
            var addMember = await organizerClient.PostAsJsonAsync(
                $"/api/grzybobrania/{id}/members",
                new { grzybiarzId = member.Id, rola = "Grzybiarz" });
            Assert.AreEqual(HttpStatusCode.Created, addMember.StatusCode);

            var members = await memberClient.GetFromJsonAsync<JsonElement>(
                $"/api/grzybobrania/{id}/members");

            var regularMember = members.EnumerateArray()
                .Single(memberRow => memberRow.GetProperty("grzybiarzId").GetInt32() == member.Id);
            Assert.AreEqual("Grzybiarz", regularMember.GetProperty("rola").GetString());
        }
    }

    [TestMethod]
    public async Task Put_OrganizerCanUpdateButRegularMemberCannot()
    {
        var (organizerClient, _, _) = await _factory.CreateJwtClientAsync(
            email: $"organizer-{Guid.NewGuid():N}@example.test");
        var (memberClient, member, _) = await _factory.CreateJwtClientAsync(
            email: $"member-{Guid.NewGuid():N}@example.test");
        using (organizerClient)
        using (memberClient)
        {
            var create = await organizerClient.PostAsJsonAsync(
                "/api/grzybobrania",
                ValidRequest("Wyprawa"));
            var created = await create.Content.ReadFromJsonAsync<JsonElement>();
            var id = created.GetProperty("grzybobranieId").GetInt32();
            var addMember = await organizerClient.PostAsJsonAsync(
                $"/api/grzybobrania/{id}/members",
                new { grzybiarzId = member.Id, rola = "Grzybiarz" });
            Assert.AreEqual(HttpStatusCode.Created, addMember.StatusCode);

            var organizerUpdate = await organizerClient.PutAsJsonAsync(
                $"/api/grzybobrania/{id}",
                ValidRequest("Zmieniona przez organizatora"));
            Assert.AreEqual(HttpStatusCode.OK, organizerUpdate.StatusCode);

            var memberUpdate = await memberClient.PutAsJsonAsync(
                $"/api/grzybobrania/{id}",
                ValidRequest("Nieautoryzowana zmiana"));
            Assert.AreEqual(HttpStatusCode.Forbidden, memberUpdate.StatusCode);

            var unchanged = await organizerClient.GetFromJsonAsync<JsonElement>(
                $"/api/grzybobrania/{id}");
            Assert.AreEqual("Zmieniona przez organizatora", unchanged.GetProperty("nazwa").GetString());
        }
    }

    [TestMethod]
    public async Task DeleteMember_OrganizerCanRemoveAnotherMember()
    {
        var (organizerClient, _, _) = await _factory.CreateJwtClientAsync(
            email: $"organizer-{Guid.NewGuid():N}@example.test");
        var (memberClient, member, _) = await _factory.CreateJwtClientAsync(
            email: $"member-{Guid.NewGuid():N}@example.test");
        using (organizerClient)
        using (memberClient)
        {
            var create = await organizerClient.PostAsJsonAsync(
                "/api/grzybobrania",
                ValidRequest("Wyprawa"));
            var created = await create.Content.ReadFromJsonAsync<JsonElement>();
            var id = created.GetProperty("grzybobranieId").GetInt32();
            var addMember = await organizerClient.PostAsJsonAsync(
                $"/api/grzybobrania/{id}/members",
                new { grzybiarzId = member.Id, rola = "Grzybiarz" });
            Assert.AreEqual(HttpStatusCode.Created, addMember.StatusCode);

            var remove = await organizerClient.DeleteAsync(
                $"/api/grzybobrania/{id}/members/{member.Id}");
            Assert.AreEqual(HttpStatusCode.NoContent, remove.StatusCode);

            var members = await organizerClient.GetFromJsonAsync<JsonElement>(
                $"/api/grzybobrania/{id}/members");
            Assert.AreEqual(1, members.GetArrayLength());
            Assert.AreNotEqual(member.Id, members[0].GetProperty("grzybiarzId").GetInt32());
        }
    }

    [TestMethod]
    public async Task DeleteMember_RegularMemberIsForbiddenAndLastOrganizerCannotRemoveSelf()
    {
        var (organizerClient, organizer, _) = await _factory.CreateJwtClientAsync(
            email: $"organizer-{Guid.NewGuid():N}@example.test");
        var (memberClient, member, _) = await _factory.CreateJwtClientAsync(
            email: $"member-{Guid.NewGuid():N}@example.test");
        using (organizerClient)
        using (memberClient)
        {
            var create = await organizerClient.PostAsJsonAsync(
                "/api/grzybobrania",
                ValidRequest("Wyprawa"));
            var created = await create.Content.ReadFromJsonAsync<JsonElement>();
            var id = created.GetProperty("grzybobranieId").GetInt32();
            var addMember = await organizerClient.PostAsJsonAsync(
                $"/api/grzybobrania/{id}/members",
                new { grzybiarzId = member.Id, rola = "Grzybiarz" });
            Assert.AreEqual(HttpStatusCode.Created, addMember.StatusCode);

            var forbidden = await memberClient.DeleteAsync(
                $"/api/grzybobrania/{id}/members/{organizer.Id}");
            var selfRemoval = await organizerClient.DeleteAsync(
                $"/api/grzybobrania/{id}/members/{organizer.Id}");

            Assert.AreEqual(HttpStatusCode.Forbidden, forbidden.StatusCode);
            Assert.AreEqual(HttpStatusCode.Forbidden, selfRemoval.StatusCode);
        }
    }

    [TestMethod]
    public async Task DeleteMember_RegularMemberCanLeaveSelf()
    {
        var (organizerClient, _, _) = await _factory.CreateJwtClientAsync(
            email: $"organizer-{Guid.NewGuid():N}@example.test");
        var (memberClient, member, _) = await _factory.CreateJwtClientAsync(
            email: $"member-{Guid.NewGuid():N}@example.test");
        using (organizerClient)
        using (memberClient)
        {
            var create = await organizerClient.PostAsJsonAsync(
                "/api/grzybobrania",
                ValidRequest("Wyprawa"));
            var created = await create.Content.ReadFromJsonAsync<JsonElement>();
            var id = created.GetProperty("grzybobranieId").GetInt32();
            var addMember = await organizerClient.PostAsJsonAsync(
                $"/api/grzybobrania/{id}/members",
                new { grzybiarzId = member.Id, rola = "Grzybiarz" });
            Assert.AreEqual(HttpStatusCode.Created, addMember.StatusCode);

            var leave = await memberClient.DeleteAsync(
                $"/api/grzybobrania/{id}/members/{member.Id}");
            Assert.AreEqual(HttpStatusCode.NoContent, leave.StatusCode);

            var members = await organizerClient.GetFromJsonAsync<JsonElement>(
                $"/api/grzybobrania/{id}/members");
            Assert.AreEqual(1, members.GetArrayLength());
            Assert.AreNotEqual(member.Id, members[0].GetProperty("grzybiarzId").GetInt32());
        }
    }

    [TestMethod]
    public async Task DeleteMember_OrganizerCanLeaveAfterPromotingAnotherOrganizer()
    {
        var (organizerClient, organizer, _) = await _factory.CreateJwtClientAsync(
            email: $"organizer-{Guid.NewGuid():N}@example.test");
        var (coOrganizerClient, coOrganizer, _) = await _factory.CreateJwtClientAsync(
            email: $"co-organizer-{Guid.NewGuid():N}@example.test");
        using (organizerClient)
        using (coOrganizerClient)
        {
            var create = await organizerClient.PostAsJsonAsync(
                "/api/grzybobrania",
                ValidRequest("Wyprawa"));
            var created = await create.Content.ReadFromJsonAsync<JsonElement>();
            var id = created.GetProperty("grzybobranieId").GetInt32();
            var addMember = await organizerClient.PostAsJsonAsync(
                $"/api/grzybobrania/{id}/members",
                new { grzybiarzId = coOrganizer.Id, rola = "Organizator" });
            Assert.AreEqual(HttpStatusCode.Created, addMember.StatusCode);

            var leave = await organizerClient.DeleteAsync(
                $"/api/grzybobrania/{id}/members/{organizer.Id}");
            Assert.AreEqual(HttpStatusCode.NoContent, leave.StatusCode);

            var members = await coOrganizerClient.GetFromJsonAsync<JsonElement>(
                $"/api/grzybobrania/{id}/members");
            Assert.AreEqual(1, members.GetArrayLength());
            Assert.AreEqual(coOrganizer.Id, members[0].GetProperty("grzybiarzId").GetInt32());
        }
    }

    [TestMethod]
    public async Task GetAll_ReturnsPlainArrayContainingCreatedItem()
    {
        var created = await CreateAsync(ValidRequest("Lista"));
        var id = created.GetProperty("grzybobranieId").GetInt32();

        var list = await _client.GetFromJsonAsync<JsonElement>("/api/grzybobrania");

        Assert.AreEqual(JsonValueKind.Array, list.ValueKind);
        Assert.IsTrue(list.EnumerateArray().Any(i => i.GetProperty("grzybobranieId").GetInt32() == id));
    }

    [TestMethod]
    public async Task Get_UnknownId_Returns404()
    {
        var response = await _client.GetAsync("/api/grzybobrania/999999");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Put_UpdatesItem()
    {
        var created = await CreateAsync();
        var id = created.GetProperty("grzybobranieId").GetInt32();

        var response = await _client.PutAsJsonAsync(
            $"/api/grzybobrania/{id}",
            ValidRequest("Zmienione", GrzybobranieStatusDto.W_TOKU));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var item = await _client.GetFromJsonAsync<JsonElement>($"/api/grzybobrania/{id}");
        Assert.AreEqual("Zmienione", item.GetProperty("nazwa").GetString());
        Assert.AreEqual(GrzybobranieStatusDto.W_TOKU.ToString(), item.GetProperty("status").GetString());
    }

    [TestMethod]
    public async Task Put_UnknownId_ReturnsNotFoundForUserAndAdmin()
    {
        var response = await _client.PutAsJsonAsync("/api/grzybobrania/999999", ValidRequest());
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);

        var (adminClient, _, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        using (adminClient)
        {
            var adminResponse = await adminClient.PutAsJsonAsync("/api/grzybobrania/999999", ValidRequest());
            Assert.AreEqual(HttpStatusCode.NotFound, adminResponse.StatusCode);
        }
    }

    [TestMethod]
    public async Task AddMember_UnknownGrzybobranie_ReturnsBadRequest()
    {
        var (_, user, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Uzytkownik);
        var response = await _client.PostAsJsonAsync(
            "/api/grzybobrania/999999/members",
            new { grzybiarzId = user.Id, rola = "Grzybiarz" });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task AdminRole_GrantsAccessToUnjoinedGrzybobranie()
    {
        var created = await CreateAsync();
        var id = created.GetProperty("grzybobranieId").GetInt32();
        var (adminClient, _, _) = await _factory.CreateJwtClientAsync(
            rola: RolaUzytkownika.Admin);
        using (adminClient)
        {
            var list = await adminClient.GetFromJsonAsync<JsonElement[]>("/api/grzybobrania");
            Assert.IsNotNull(list);
            Assert.IsTrue(list.Any(item => item.GetProperty("grzybobranieId").GetInt32() == id));

            var update = await adminClient.PutAsJsonAsync(
                $"/api/grzybobrania/{id}",
                ValidRequest("Niedozwolona edycja"));
            Assert.AreEqual(HttpStatusCode.OK, update.StatusCode);
        }
    }

    [TestMethod]
    public async Task Post_MissingNazwa_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/grzybobrania", new
        {
            lokalizacja = "Las",
            dataOd = "2026-09-01T08:00:00Z",
            dataDo = "2026-09-01T16:00:00Z",
        });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Post_MissingDates_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/grzybobrania", new { nazwa = "Bez dat", lokalizacja = "Las" });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Post_EndBeforeStart_Returns400ProblemDetails()
    {
        var response = await _client.PostAsJsonAsync("/api/grzybobrania", new
        {
            nazwa = "Odwrotne daty",
            lokalizacja = "Las",
            dataOd = "2026-09-02T08:00:00Z",
            dataDo = "2026-09-01T08:00:00Z",
        });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        StringAssert.Contains(problem.GetProperty("detail").GetString(), "DataDo");
    }

    [TestMethod]
    public async Task Put_EndBeforeStart_Returns400()
    {
        var created = await CreateAsync();
        var id = created.GetProperty("grzybobranieId").GetInt32();

        var response = await _client.PutAsJsonAsync($"/api/grzybobrania/{id}", new
        {
            nazwa = "X",
            lokalizacja = "Las",
            dataOd = "2026-09-02T08:00:00Z",
            dataDo = "2026-09-01T08:00:00Z",
            status = GrzybobranieStatusDto.PLANOWANE.ToString(),
        });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    [DataRow(GrzybobranieStatusDto.PLANOWANE)]
    [DataRow(GrzybobranieStatusDto.ODROCZONE)]
    [DataRow(GrzybobranieStatusDto.W_TOKU)]
    [DataRow(GrzybobranieStatusDto.ZAKONCZONE)]
    [DataRow(GrzybobranieStatusDto.ZARCHIWIZOWANE)]
    public async Task Status_RoundTripsAsUpperSnakeCase(GrzybobranieStatusDto status)
    {
        var created = await CreateAsync(ValidRequest(status: status));

        Assert.AreEqual(status.ToString(), created.GetProperty("status").GetString());
    }
}
