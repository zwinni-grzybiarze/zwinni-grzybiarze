using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using OS.Services;
using OS.WebApi.Hubs;

namespace OS.WebApi.IntegrationTests;

[TestClass]
public sealed class NotificationsHubTests
{
    private ApiFactory _factory = null!;

    [TestInitialize]
    public void Initialize() => _factory = new ApiFactory();

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task Negotiate_Anonymous_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync("/hubs/notifications/negotiate?negotiateVersion=1", content: null);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Negotiate_Authenticated_ReturnsOk()
    {
        using var factory = _factory.CreateAuthenticatedFactory("hub@example.test");
        using var client = factory.CreateClient();

        var response = await client.PostAsync("/hubs/notifications/negotiate?negotiateVersion=1", content: null);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task Negotiate_WithJwtBearer_ReturnsOk()
    {
        using var client = _factory.CreateClient();
        var jwt = CreateJwtForUser(42);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);

        var response = await client.PostAsync("/hubs/notifications/negotiate?negotiateVersion=1", content: null);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task Negotiate_WithAccessTokenQuery_ReturnsOk()
    {
        using var client = _factory.CreateClient();
        var jwt = CreateJwtForUser(42);

        var response = await client.PostAsync(
            $"/hubs/notifications/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(jwt)}",
            content: null);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task JoinUser_UsesClaimUserId_NotClientInput()
    {
        var groups = new TrackingGroupManager();
        var hub = new NotificationsHub
        {
            Context = new StubHubCallerContext(
                "conn-1",
                PrincipalWithUserId("7")),
            Groups = groups,
        };

        await hub.JoinUser();

        CollectionAssert.AreEqual(new[] { ("conn-1", "user:7") }, groups.Added);
    }

    [TestMethod]
    public async Task JoinUser_MissingUserIdClaim_ThrowsHubException()
    {
        var hub = new NotificationsHub
        {
            Context = new StubHubCallerContext(
                "conn-1",
                new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.Email, "x@example.test")],
                    authenticationType: "Test"))),
            Groups = new TrackingGroupManager(),
        };

        var ex = await Assert.ThrowsExactlyAsync<HubException>(() => hub.JoinUser());
        Assert.AreEqual("Authenticated user id is missing.", ex.Message);
    }

    [TestMethod]
    public async Task LeaveUser_RemovesOwnGroupOnly()
    {
        var groups = new TrackingGroupManager();
        var hub = new NotificationsHub
        {
            Context = new StubHubCallerContext(
                "conn-9",
                PrincipalWithUserId("15")),
            Groups = groups,
        };

        await hub.LeaveUser();

        CollectionAssert.AreEqual(new[] { ("conn-9", "user:15") }, groups.Removed);
    }

    [TestMethod]
    public void UserGroup_UsesStablePrefix()
    {
        Assert.AreEqual("user:42", NotificationsHub.UserGroup(42));
    }

    private static string CreateJwtForUser(int userId)
    {
        var options = new AuthOptions { Secret = "integration-tests-jwt-secret-at-least-32-bytes" };
        var auth = new AuthService(options, null!, null!, null!);
        return auth.CreateJwt(new OS.Model.Grzybiarz
        {
            Id = userId,
            Email = "jwt-hub@example.test",
            Imie = "Hub",
            Nazwisko = "User",
        });
    }

    private static ClaimsPrincipal PrincipalWithUserId(string userId) =>
        new(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId)],
            authenticationType: "Test"));

    private sealed class TrackingGroupManager : IGroupManager
    {
        public List<(string ConnectionId, string GroupName)> Added { get; } = [];
        public List<(string ConnectionId, string GroupName)> Removed { get; } = [];

        public Task AddToGroupAsync(
            string connectionId,
            string groupName,
            CancellationToken cancellationToken = default)
        {
            Added.Add((connectionId, groupName));
            return Task.CompletedTask;
        }

        public Task RemoveFromGroupAsync(
            string connectionId,
            string groupName,
            CancellationToken cancellationToken = default)
        {
            Removed.Add((connectionId, groupName));
            return Task.CompletedTask;
        }
    }

    private sealed class StubHubCallerContext(string connectionId, ClaimsPrincipal user) : HubCallerContext
    {
        public override string ConnectionId { get; } = connectionId;
        public override string? UserIdentifier =>
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        public override ClaimsPrincipal User { get; } = user;
        public override CancellationToken ConnectionAborted => CancellationToken.None;
        public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();
        public override IFeatureCollection Features { get; } = new FeatureCollection();
        public override void Abort() { }
    }
}
