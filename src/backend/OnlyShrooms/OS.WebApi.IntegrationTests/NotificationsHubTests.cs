using Microsoft.AspNetCore.SignalR;
using OS.WebApi.Hubs;

namespace OS.WebApi.IntegrationTests;

[TestClass]
public sealed class NotificationsHubTests
{
    [TestMethod]
    public async Task JoinUser_NonInteger_ThrowsHubException()
    {
        var hub = new NotificationsHub();

        var ex = await Assert.ThrowsExactlyAsync<HubException>(() => hub.JoinUser("abc"));
        Assert.AreEqual("userId must be a positive integer.", ex.Message);
    }

    [TestMethod]
    public async Task JoinUser_NonPositive_ThrowsHubException()
    {
        var hub = new NotificationsHub();

        var ex = await Assert.ThrowsExactlyAsync<HubException>(() => hub.JoinUser("0"));
        Assert.AreEqual("userId must be a positive integer.", ex.Message);
    }

    [TestMethod]
    public void UserGroup_UsesStablePrefix()
    {
        Assert.AreEqual("user:42", NotificationsHub.UserGroup(42));
    }
}
