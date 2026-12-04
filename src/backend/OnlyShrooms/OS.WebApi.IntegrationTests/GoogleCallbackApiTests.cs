using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using OS.WebApiDto;

namespace OS.WebApi.IntegrationTests;

[TestClass]
public sealed class GoogleCallbackApiTests
{
    private static async Task<HttpResponseMessage> CallCallbackAsync(ClaimsPrincipal principal)
    {
        await using var factory = new GoogleCallbackApiFactory(principal);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/google/callback");
        request.Headers.Add("Cookie", GoogleCallbackApiFactory.CookieHeader);
        return await client.SendAsync(request);
    }

    [TestMethod]
    public async Task FullLogin_IssuedJwt_AuthenticatesGetMe()
    {
        await using var factory = new GoogleCallbackApiFactory(GoogleCallbackApiFactory.CreatePrincipal());
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var callback = new HttpRequestMessage(HttpMethod.Get, "/api/auth/google/callback");
        callback.Headers.Add("Cookie", GoogleCallbackApiFactory.CookieHeader);
        var redirect = await client.SendAsync(callback);
        var location = redirect.Headers.Location!.OriginalString;
        var code = Uri.UnescapeDataString(location[(location.IndexOf("code=", StringComparison.Ordinal) + "code=".Length)..]);

        var exchange = await client.PostAsJsonAsync("/api/auth/exchange", new ExchangeCodeRequest { Code = code });
        var token = (await exchange.Content.ReadFromJsonAsync<TokenResponse>())!.Token;
        using var me = new HttpRequestMessage(HttpMethod.Get, "/api/grzybiarze/me");
        me.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await client.SendAsync(me);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<GrzybiarzResponse>();
        Assert.AreEqual("callback@example.com", body!.Email);
        Assert.AreEqual("Jan", body.Imie);
    }

    [TestMethod]
    public async Task Startup_WithTooShortJwtSecret_Fails()
    {
        await using var factory = new ShortSecretApiFactory();

        Assert.IsNotNull(await Assert.ThrowsAsync<Exception>(() => Task.Run(() => factory.CreateClient())));
    }

    private sealed class ShortSecretApiFactory : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Jwt:Secret", "too-short");
        }
    }

    [TestMethod]
    public async Task Callback_MissingSubject_ReturnsUnauthorized()
    {
        var response = await CallCallbackAsync(GoogleCallbackApiFactory.CreatePrincipal(sub: null));

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Callback_MissingEmail_ReturnsUnauthorized()
    {
        var response = await CallCallbackAsync(GoogleCallbackApiFactory.CreatePrincipal(email: null));

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("false")]
    public async Task Callback_UnverifiedEmail_ReturnsUnauthorized(string? emailVerified)
    {
        var response = await CallCallbackAsync(GoogleCallbackApiFactory.CreatePrincipal(emailVerified: emailVerified));

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Callback_ValidPrincipal_RedirectsWithOneTimeCode_AndTokenHasOnlyWhitelistedClaims()
    {
        await using var factory = new GoogleCallbackApiFactory(GoogleCallbackApiFactory.CreatePrincipal());
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/google/callback");
        request.Headers.Add("Cookie", GoogleCallbackApiFactory.CookieHeader);

        var response = await client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!.OriginalString;
        StringAssert.StartsWith(location, "http://localhost:8080/#/auth/callback?code=");
        Assert.IsFalse(location.Contains("token="));
        Assert.IsFalse(location.Contains("email="));

        var code = location[(location.IndexOf("code=", StringComparison.Ordinal) + "code=".Length)..];
        var exchange = await client.PostAsJsonAsync("/api/auth/exchange", new ExchangeCodeRequest { Code = Uri.UnescapeDataString(code) });
        Assert.AreEqual(HttpStatusCode.OK, exchange.StatusCode);

        var body = await exchange.Content.ReadFromJsonAsync<TokenResponse>();
        var jwt = new JwtSecurityTokenHandler { MapInboundClaims = false }.ReadJwtToken(body!.Token);
        var types = jwt.Claims.Select(c => c.Type).Where(t => t is not ("iss" or "aud" or "exp")).ToList();
        CollectionAssert.AreEquivalent(
            new[] { ClaimTypes.NameIdentifier, ClaimTypes.Email, ClaimTypes.GivenName, ClaimTypes.Surname, ClaimTypes.Name, ClaimTypes.Role },
            types);
    }
}
