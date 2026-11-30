using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using OS.Services;

namespace OS.Services.Tests;

[TestClass]
public class AuthServiceTest
{
    private static readonly AuthOptions Options = new()
    {
        Secret = "unit-tests-jwt-secret-at-least-32-bytes",
    };

    [TestMethod]
    public void CreateJwt_ContainsOnlyWhitelistedClaims()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "sub-1"),
            new Claim(ClaimTypes.Email, "jan@example.com"),
            new Claim(ClaimTypes.GivenName, "Jan"),
            new Claim(ClaimTypes.Surname, "Kowalski"),
            new Claim("email_verified", "true"),
            new Claim("http://schemas.microsoft.com/claims/authnmethodsreferences", "Google"),
        ], "Google"));

        var jwt = new AuthService(Options, null!, null!, null!).CreateJwt(principal);
        var token = new JwtSecurityTokenHandler { MapInboundClaims = false }.ReadJwtToken(jwt);

        var types = token.Claims.Select(c => c.Type).Where(t => t is not ("iss" or "aud" or "exp")).ToList();
        CollectionAssert.AreEquivalent(
            new[] { ClaimTypes.NameIdentifier, ClaimTypes.Email, ClaimTypes.GivenName, ClaimTypes.Surname },
            types);
        Assert.AreEqual(Options.Issuer, token.Issuer);
        Assert.IsTrue(token.Audiences.Contains(Options.Audience));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("too-short")]
    public void AuthOptions_Validate_RejectsMissingOrShortSecret(string secret)
    {
        var options = new AuthOptions { Secret = secret };

        Assert.ThrowsExactly<InvalidOperationException>(options.Validate);
    }

    [TestMethod]
    public void AuthOptions_Validate_AcceptsLongSecret()
    {
        Options.Validate();
    }
}
