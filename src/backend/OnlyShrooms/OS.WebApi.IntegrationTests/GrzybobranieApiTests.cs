using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OS.Interfaces.Repositories;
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
    public void Initialize() => _client = _factory.CreateClient();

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
    public async Task Put_UnknownId_Returns404()
    {
        var response = await _client.PutAsJsonAsync("/api/grzybobrania/999999", ValidRequest());

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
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

    [TestMethod]
    public async Task Czlonkowie_AddListAndRemove_RoundTrip()
    {
        var created = await CreateAsync();
        var id = created.GetProperty("grzybobranieId").GetInt32();
        var grzybiarzId = await CreateGrzybiarzAsync("czlonek-api@example.test");

        var add = await _client.PostAsJsonAsync(
            $"/api/grzybobrania/{id}/czlonkowie",
            new { grzybiarzId });
        Assert.AreEqual(HttpStatusCode.OK, add.StatusCode);

        var list = await _client.GetAsync($"/api/grzybobrania/{id}/czlonkowie");
        Assert.AreEqual(HttpStatusCode.OK, list.StatusCode);
        var members = await list.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(JsonValueKind.Array, members.ValueKind);
        Assert.AreEqual(1, members.GetArrayLength());
        Assert.AreEqual(grzybiarzId, members[0].GetProperty("grzybiarzId").GetInt32());

        var detail = await _client.GetAsync($"/api/grzybobrania/{id}");
        Assert.AreEqual(HttpStatusCode.OK, detail.StatusCode);
        var body = await detail.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(1, body.GetProperty("czlonkowie").GetArrayLength());

        var remove = await _client.DeleteAsync($"/api/grzybobrania/{id}/czlonkowie/{grzybiarzId}");
        Assert.AreEqual(HttpStatusCode.NoContent, remove.StatusCode);

        var after = await _client.GetAsync($"/api/grzybobrania/{id}/czlonkowie");
        var empty = await after.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(0, empty.GetArrayLength());
    }

    private static async Task<int> CreateGrzybiarzAsync(string email)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IGrzybiarzRepository>();
        var created = await repository.AddAsync(new Grzybiarz
        {
            Email = email,
            Imie = "Ada",
            Nazwisko = "Las",
            EmailConfirmed = true,
            PasswordHash = "hash",
        });
        return created.Id;
    }
}
