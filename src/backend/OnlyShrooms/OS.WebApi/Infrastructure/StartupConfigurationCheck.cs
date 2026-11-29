using System.Text;

namespace OS.WebApi.Infrastructure;

internal static class StartupConfigurationCheck
{
    private static readonly string[] RequiredKeys =
    [
        "Jwt:Secret",
        "Authentication:Google:ClientId",
        "Authentication:Google:ClientSecret",
    ];

    public static void EnsureConfigured(IConfiguration configuration)
    {
        var missing = RequiredKeys
            .Where(key => string.IsNullOrWhiteSpace(configuration[key]))
            .ToArray();

        if (missing.Length == 0)
            return;

        var message = new StringBuilder()
            .AppendLine("Required configuration is missing:")
            .AppendLine(string.Join(Environment.NewLine, missing.Select(key => $"  - {key}")))
            .AppendLine()
            .AppendLine("Local debugging: set them as user secrets from the OS.WebApi project directory, e.g.")
            .AppendLine("  dotnet user-secrets set \"Jwt:Secret\" \"<at least 32 bytes>\"")
            .AppendLine("Container: set the matching environment variables in .env (use __ instead of :, e.g. Jwt__Secret).")
            .ToString();

        throw new InvalidOperationException(message);
    }
}
