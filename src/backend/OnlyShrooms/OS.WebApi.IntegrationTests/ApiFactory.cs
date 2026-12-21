using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OS.Interfaces.Repositories;
using OS.Interfaces.Services;
using OS.Model;

namespace OS.WebApi.IntegrationTests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private const string TestAuthScheme = "Test";
    private const string TestJwtSecret = "integration-tests-jwt-secret-at-least-32-bytes";
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"os-tests-{Guid.NewGuid():N}.db");
    private readonly string _logDirectory = Path.Combine(Path.GetTempPath(), $"os-tests-logs-{Guid.NewGuid():N}");
    public RecordingEmailSender Emails { get; } = new();
    public string LogDirectory => _logDirectory;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("hostBuilder:reloadConfigOnChange", "false");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath}");
        builder.UseSetting("Jwt:Secret", TestJwtSecret);
        builder.UseSetting("Frontend:Url", "http://localhost:8080");
        builder.UseSetting("Authentication:Google:ClientId", "test-google-client-id");
        builder.UseSetting("Authentication:Google:ClientSecret", "test-google-client-secret");
        builder.UseSetting("Frontend:Url", "http://localhost:8080");
        builder.UseSetting("Logging:Directory", _logDirectory);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }


    public HttpClient CreateAuthenticatedClient(string? email = null)
    {
        var factory = new AuthenticatedApiFactory(email);
        return factory.CreateClient();
    }

    public AuthenticatedApiFactory CreateAuthenticatedFactory(string? email = null)
        => new(email);

    public async Task<(Grzybiarz User, string Token)> CreateConfirmedUserAsync(
        string? email = null,
        string imie = "Jan",
        string nazwisko = "Grzybiarz",
        RolaUzytkownika rola = RolaUzytkownika.Uzytkownik)
    {
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<IGrzybiarzRepository>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var user = await users.AddAsync(new Grzybiarz
        {
            Email = Grzybiarz.NormalizeEmail(email ?? $"user-{Guid.NewGuid():N}@example.com"),
            Imie = imie,
            Nazwisko = nazwisko,
            EmailConfirmed = true,
            Rola = rola,
        });
        return (user, auth.CreateJwt(user));
    }

    public async Task<(HttpClient Client, Grzybiarz User, string Token)> CreateJwtClientAsync(
        string? email = null,
        string imie = "Jan",
        string nazwisko = "Grzybiarz",
        RolaUzytkownika rola = RolaUzytkownika.Uzytkownik)
    {
        var (user, token) = await CreateConfirmedUserAsync(email, imie, nazwisko, rola);
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, user, token);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
            {
                var path = _databasePath + suffix;
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }

            if (Directory.Exists(_logDirectory))
            {
                Directory.Delete(_logDirectory, recursive: true);
            }
        }
    }

    public sealed class AuthenticatedApiFactory(string? email = null) : WebApplicationFactory<Program>
    {
        private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"os-tests-auth-{Guid.NewGuid():N}.db");
        private readonly string _logDirectory = Path.Combine(Path.GetTempPath(), $"os-tests-auth-logs-{Guid.NewGuid():N}");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("hostBuilder:reloadConfigOnChange", "false");
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath}");
            builder.UseSetting("Jwt:Secret", TestJwtSecret);
            builder.UseSetting("Frontend:Url", "http://localhost:8080");
            builder.UseSetting("Authentication:Google:ClientId", "test-google-client-id");
            builder.UseSetting("Authentication:Google:ClientSecret", "test-google-client-secret");
            builder.UseSetting("Frontend:Url", "http://localhost:8080");
            builder.UseSetting("Logging:Directory", _logDirectory);

            builder.ConfigureServices(services =>
            {
                services.AddSingleton(new TestAuthSettings(email));

                services.AddAuthentication(TestAuthScheme)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthScheme, _ => { });

                services.PostConfigure<AuthenticationOptions>(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthScheme;
                    options.DefaultChallengeScheme = TestAuthScheme;
                    options.DefaultScheme = TestAuthScheme;
                });

                services.AddAuthorization(options =>
                {
                    options.FallbackPolicy = new AuthorizationPolicyBuilder(TestAuthScheme)
                        .RequireAuthenticatedUser()
                        .Build();
                });
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing)
            {
                SqliteConnection.ClearAllPools();
                foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
                {
                    var path = _databasePath + suffix;
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                }

                if (Directory.Exists(_logDirectory))
                {
                    Directory.Delete(_logDirectory, recursive: true);
                }
            }
        }

        private sealed class TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            TestAuthSettings settings,
            IGrzybiarzRepository grzybiarzRepository)
            : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
        {
            protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
            {
                var user = settings.Email is null
                    ? null
                    : await grzybiarzRepository.GetByEmailAsync(settings.Email, Context.RequestAborted);
                var claims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, user?.Id.ToString() ?? "integration-test-user"),
                    new(ClaimTypes.Name, "integration-test-user"),
                };

                if (settings.Email is not null)
                    claims.Add(new Claim(ClaimTypes.Email, settings.Email));

                var identity = new ClaimsIdentity(claims, Scheme.Name);
                var principal = new ClaimsPrincipal(identity);
                var ticket = new AuthenticationTicket(principal, Scheme.Name);

                return AuthenticateResult.Success(ticket);
            }
        }
    }

    protected sealed record TestAuthSettings(string? Email);
}

public sealed record SentEmail(
    string ToEmail,
    string Subject,
    string TextBody,
    string HtmlBody);

public sealed class RecordingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<SentEmail> _messages = new();

    public IReadOnlyCollection<SentEmail> Messages => _messages;

    public Task SendAsync(
        string toEmail,
        string subject,
        string textBody,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        _messages.Enqueue(new SentEmail(toEmail, subject, textBody, htmlBody));
        return Task.CompletedTask;
    }

    public SentEmail? LastFor(string toEmail) =>
        _messages.LastOrDefault(m =>
            string.Equals(m.ToEmail, toEmail, StringComparison.OrdinalIgnoreCase));
}
