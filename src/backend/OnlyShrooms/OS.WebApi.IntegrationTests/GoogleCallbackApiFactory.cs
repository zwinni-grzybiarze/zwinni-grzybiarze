using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using OS.WebApi.Controllers;

namespace OS.WebApi.IntegrationTests;

/// <summary>
/// Factory whose temporary Google cookie always decodes to the supplied principal,
/// so the callback endpoint can be exercised without talking to Google.
/// </summary>
public sealed class GoogleCallbackApiFactory(ClaimsPrincipal principal) : ApiFactory
{
    public const string CookieHeader = ".AspNetCore.GoogleCookie=test";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureServices(services =>
        {
            services.PostConfigure<CookieAuthenticationOptions>(GoogleCookie.Scheme, options =>
            {
                options.TicketDataFormat = new FixedTicketFormat(principal);
            });
        });
    }

    public static ClaimsPrincipal CreatePrincipal(
        string? sub = "google-sub-1",
        string? email = "callback@example.com",
        string? emailVerified = "true")
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.GivenName, "Jan"),
            new(ClaimTypes.Surname, "Kowalski"),
            new("http://schemas.microsoft.com/claims/authnmethodsreferences", "Google"),
        };
        if (sub is not null) claims.Add(new Claim(ClaimTypes.NameIdentifier, sub));
        if (email is not null) claims.Add(new Claim(ClaimTypes.Email, email));
        if (emailVerified is not null) claims.Add(new Claim("email_verified", emailVerified));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, GoogleCookie.Scheme));
    }

    private sealed class FixedTicketFormat(ClaimsPrincipal principal) : ISecureDataFormat<AuthenticationTicket>
    {
        private AuthenticationTicket CreateTicket() => new(
            principal,
            new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(5) },
            GoogleCookie.Scheme);

        public string Protect(AuthenticationTicket data) => "test";

        public string Protect(AuthenticationTicket data, string? purpose) => "test";

        public AuthenticationTicket? Unprotect(string? protectedText) => CreateTicket();

        public AuthenticationTicket? Unprotect(string? protectedText, string? purpose) => CreateTicket();
    }
}
