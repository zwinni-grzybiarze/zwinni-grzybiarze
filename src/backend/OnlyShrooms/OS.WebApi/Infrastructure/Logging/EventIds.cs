using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace OS.WebApi.Infrastructure.Logging;

public static partial class EventIds
{
    public const string HeaderName = "X-Event-Id";
    public const string ItemKey = "OnlyShrooms.EventId";
    public const string LoggedItemKey = "OnlyShrooms.ErrorLogged";
    public const string Missing = "--------";

    [GeneratedRegex("^[0-9A-Fa-f]{8}$", RegexOptions.CultureInvariant)]
    private static partial Regex HexIdRegex();

    public static string Create() => Convert.ToHexString(RandomNumberGenerator.GetBytes(4));

    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) && HexIdRegex().IsMatch(value);

    public static string Normalize(string? value) =>
        IsValid(value) ? value!.ToUpperInvariant() : Create();

    public static string Get(HttpContext context)
    {
        if (context.Items.TryGetValue(ItemKey, out var stored) && stored is string eventId && IsValid(eventId))
            return eventId.ToUpperInvariant();

        var created = Create();
        context.Items[ItemKey] = created;
        return created;
    }

    public static void MarkLogged(HttpContext context) => context.Items[LoggedItemKey] = true;

    public static bool WasLogged(HttpContext context) =>
        context.Items.TryGetValue(LoggedItemKey, out var value) && value is true;
}
