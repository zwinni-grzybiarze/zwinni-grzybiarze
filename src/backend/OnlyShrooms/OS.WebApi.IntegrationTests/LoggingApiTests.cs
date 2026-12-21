using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using OS.Model;

namespace OS.WebApi.IntegrationTests;

[TestClass]
public sealed partial class LoggingApiTests
{
    private static readonly Regex EventIdRegex = EventIdPattern();
    private ApiFactory _factory = null!;

    [TestInitialize]
    public void Initialize() => _factory = new ApiFactory();

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task Boom_ReturnsGeneric500WithEventId_AndWritesBackLog()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/__test/boom");
        var body = await response.Content.ReadAsStringAsync();
        var problem = JsonSerializer.Deserialize<JsonElement>(body);

        Assert.AreEqual(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.IsTrue(response.Headers.TryGetValues("X-Event-Id", out var headerValues));
        var headerId = headerValues.Single();
        Assert.IsTrue(EventIdRegex.IsMatch(headerId));
        Assert.AreEqual(headerId, problem.GetProperty("eventId").GetString());
        Assert.AreEqual("Wystąpił nieoczekiwany błąd.", problem.GetProperty("detail").GetString());
        Assert.IsFalse(body.Contains("Test boom", StringComparison.Ordinal));
        Assert.IsFalse(body.Contains("InvalidOperationException", StringComparison.Ordinal));

        var backLog = await WaitForLogAsync("back.log");
        StringAssert.Contains(backLog, headerId);
        StringAssert.Contains(backLog, "Test boom");
    }

    [TestMethod]
    public async Task ValidationFailure_IncludesEventIdInProblemDetails()
    {
        var auth = await _factory.CreateJwtClientAsync();
        using var client = auth.Client;
        var response = await client.PostAsJsonAsync("/api/grzybobrania", new
        {
            nazwa = "Odwrotne daty",
            lokalizacja = "Las",
            dataOd = "2026-09-02T08:00:00Z",
            dataDo = "2026-09-01T08:00:00Z",
        });
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var eventId = problem.GetProperty("eventId").GetString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(eventId));
        Assert.IsTrue(EventIdRegex.IsMatch(eventId));
        StringAssert.Contains(problem.GetProperty("detail").GetString(), "DataDo");
    }

    [TestMethod]
    public async Task FrontendIngest_WritesFrontLog()
    {
        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/logs/frontend", new
        {
            events = new[]
            {
                new
                {
                    eventId = "A1B2C3D4",
                    level = "WARNING",
                    message = "frontend boom",
                    logger = "onlyshrooms",
                },
            },
        });

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        var frontLog = await WaitForLogAsync("front.log");
        StringAssert.Contains(frontLog, "A1B2C3D4");
        StringAssert.Contains(frontLog, "frontend boom");
    }

    [TestMethod]
    public async Task AdminLogs_RequireAdmin_AndAllowViewAndDownload()
    {
        using var anonymous = _factory.CreateClient();
        var ingest = await anonymous.PostAsJsonAsync("/api/logs/frontend", new
        {
            events = new[]
            {
                new { eventId = "FFFFFFFF", level = "ERROR", message = "visible to admin", logger = "test" },
            },
        });
        Assert.AreEqual(HttpStatusCode.NoContent, ingest.StatusCode);
        await WaitForLogAsync("front.log");

        var user = await _factory.CreateJwtClientAsync();
        using var userClient = user.Client;
        var forbidden = await userClient.GetAsync("/api/admin/logs");
        Assert.AreEqual(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var admin = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        using var adminClient = admin.Client;
        var listResponse = await adminClient.GetAsync("/api/admin/logs");
        Assert.AreEqual(HttpStatusCode.OK, listResponse.StatusCode);
        var days = await listResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(JsonValueKind.Array, days.ValueKind);
        Assert.IsTrue(days.GetArrayLength() >= 1);

        var today = DateTime.Now;
        var view = await adminClient.GetAsync($"/api/admin/logs/{today:yyyy}/{today:MM}/{today:dd}/front");
        Assert.AreEqual(HttpStatusCode.OK, view.StatusCode);
        var text = await view.Content.ReadAsStringAsync();
        StringAssert.Contains(text, "FFFFFFFF");

        var download = await adminClient.GetAsync($"/api/admin/logs/{today:yyyy}/{today:MM}/{today:dd}/front?download=true");
        Assert.AreEqual(HttpStatusCode.OK, download.StatusCode);
        Assert.IsTrue(download.Content.Headers.ContentDisposition?.FileName?.Contains("front.log") == true
            || download.Content.Headers.ContentDisposition?.FileNameStar?.Contains("front.log") == true);

        // HttpClient normalizes unescaped `..` before the request is sent; encode it so
        // the admin endpoint, not the SPA fallback, has to reject the path.
        var unknownSource = await adminClient.GetAsync($"/api/admin/logs/{today:yyyy}/{today:MM}/{today:dd}/passwd");
        Assert.AreEqual(HttpStatusCode.NotFound, unknownSource.StatusCode);

        // Encoded `..` does not match the log route; the SPA fallback may return index.html.
        // The important guarantee is that the request cannot read another log file.
        foreach (var path in new[]
        {
            $"/api/admin/logs/{today:yyyy}/{today:MM}/{today:dd}/%2e%2e/front",
            $"/api/admin/logs/{today:yyyy}/{today:MM}/{today:dd}/..%2ffront",
        })
        {
            var traversal = await adminClient.GetAsync(path);
            var traversalBody = await traversal.Content.ReadAsStringAsync();
            Assert.AreNotEqual("text/plain", traversal.Content.Headers.ContentType?.MediaType);
            Assert.IsFalse(traversalBody.Contains("FFFFFFFF", StringComparison.Ordinal));
            Assert.IsFalse(traversalBody.Contains("visible to admin", StringComparison.Ordinal));
        }
    }

    private async Task<string> WaitForLogAsync(string fileName)
    {
        var today = DateTime.Now;
        var path = Path.Combine(
            _factory.LogDirectory,
            today.ToString("yyyy"),
            today.ToString("MM"),
            today.ToString("dd"),
            fileName);

        for (var i = 0; i < 20; i++)
        {
            if (File.Exists(path))
            {
                var text = await File.ReadAllTextAsync(path);
                if (!string.IsNullOrWhiteSpace(text))
                    return text;
            }

            await Task.Delay(50);
        }

        Assert.Fail($"Expected log file {path}");
        return string.Empty;
    }

    [GeneratedRegex("^[0-9A-F]{8}$")]
    private static partial Regex EventIdPattern();
}
