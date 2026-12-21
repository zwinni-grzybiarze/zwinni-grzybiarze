using System.Globalization;
using System.Text;

namespace OS.WebApi.Infrastructure.Logging;

public sealed class LogFileStore
{
    public const string FrontFile = "front.log";
    public const string BackFile = "back.log";
    public const string DatabaseFile = "database.log";
    public const int DefaultRetainedDays = 30;
    public const int ViewTailBytes = 256 * 1024;

    private static readonly HashSet<string> AllowedSources = new(StringComparer.OrdinalIgnoreCase)
    {
        "front",
        "back",
        "database",
    };

    private readonly object _frontGate = new();

    public LogFileStore(string rootDirectory, int retainedDays)
    {
        RootDirectory = Path.GetFullPath(rootDirectory);
        RetainedDays = retainedDays > 0 ? retainedDays : DefaultRetainedDays;
        Directory.CreateDirectory(RootDirectory);
    }

    public string RootDirectory { get; }
    public int RetainedDays { get; }

    public static string ResolveDirectory(IConfiguration configuration, IHostEnvironment environment)
    {
        var configured = configuration["Logging:Directory"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return Path.IsPathRooted(configured)
                ? configured
                : Path.Combine(environment.ContentRootPath, configured);
        }

        return Path.Combine(environment.ContentRootPath, "logs");
    }

    public static int ResolveRetainedDays(IConfiguration configuration) =>
        int.TryParse(configuration["Logging:RetainedDays"], out var days) && days > 0
            ? days
            : DefaultRetainedDays;

    public static bool IsDatabaseCategory(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
            return false;

        return source.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
            || source.StartsWith("Microsoft.Data.Sqlite", StringComparison.Ordinal)
            || source.StartsWith("OS.Repository", StringComparison.Ordinal);
    }

    public void AppendFrontend(string eventId, string level, string message, string? exception)
    {
        var now = DateTimeOffset.Now;
        var path = DayFilePath(now, FrontFile);
        var line = LogLineFormatter.Format(now, LogLineFormatter.LevelToken(level), eventId, message, exception);
        lock (_frontGate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(path, line);
        }
    }

    public IReadOnlyList<LogDayInfo> ListDays()
    {
        var cutoff = DateOnly.FromDateTime(DateTime.Now.Date.AddDays(1 - RetainedDays));
        var days = new List<LogDayInfo>();
        if (!Directory.Exists(RootDirectory))
            return days;

        foreach (var yearDir in Directory.EnumerateDirectories(RootDirectory))
        {
            if (!int.TryParse(Path.GetFileName(yearDir), out var year) || year is < 2000 or > 2100)
                continue;

            foreach (var monthDir in Directory.EnumerateDirectories(yearDir))
            {
                if (!int.TryParse(Path.GetFileName(monthDir), out var month) || month is < 1 or > 12)
                    continue;

                foreach (var dayDir in Directory.EnumerateDirectories(monthDir))
                {
                    if (!int.TryParse(Path.GetFileName(dayDir), out var day) || day is < 1 or > 31)
                        continue;

                    DateOnly date;
                    try
                    {
                        date = new DateOnly(year, month, day);
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        continue;
                    }

                    if (date < cutoff)
                        continue;

                    var files = new List<string>();
                    if (File.Exists(Path.Combine(dayDir, FrontFile))) files.Add("front");
                    if (File.Exists(Path.Combine(dayDir, BackFile))) files.Add("back");
                    if (File.Exists(Path.Combine(dayDir, DatabaseFile))) files.Add("database");
                    if (files.Count == 0)
                        continue;

                    days.Add(new LogDayInfo(date, files));
                }
            }
        }

        days.Sort((a, b) => b.Date.CompareTo(a.Date));
        return days;
    }

    public bool TryResolveFile(int year, int month, int day, string source, out string path, out string downloadName)
    {
        path = string.Empty;
        downloadName = string.Empty;
        if (!AllowedSources.Contains(source))
            return false;

        DateOnly date;
        try
        {
            date = new DateOnly(year, month, day);
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }

        var fileName = source.ToLowerInvariant() switch
        {
            "front" => FrontFile,
            "back" => BackFile,
            _ => DatabaseFile,
        };

        var candidate = Path.GetFullPath(Path.Combine(
            RootDirectory,
            date.ToString("yyyy", CultureInfo.InvariantCulture),
            date.ToString("MM", CultureInfo.InvariantCulture),
            date.ToString("dd", CultureInfo.InvariantCulture),
            fileName));

        if (!candidate.StartsWith(RootDirectory, StringComparison.Ordinal))
            return false;

        path = candidate;
        downloadName = $"{date:yyyy-MM-dd}-{fileName}";
        return true;
    }

    public async Task<(string Content, bool Truncated)> ReadForViewAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
            return (string.Empty, false);

        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        if (stream.Length <= ViewTailBytes)
        {
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return (await reader.ReadToEndAsync(cancellationToken), false);
        }

        stream.Seek(-ViewTailBytes, SeekOrigin.End);
        using var tailReader = new StreamReader(stream, Encoding.UTF8);
        var tail = await tailReader.ReadToEndAsync(cancellationToken);
        var firstBreak = tail.IndexOf('\n');
        if (firstBreak >= 0 && firstBreak < tail.Length - 1)
            tail = tail[(firstBreak + 1)..];
        return (tail, true);
    }

    public void DeleteExpiredDays()
    {
        var cutoff = DateOnly.FromDateTime(DateTime.Now.Date.AddDays(1 - RetainedDays));
        if (!Directory.Exists(RootDirectory))
            return;

        foreach (var yearDir in Directory.EnumerateDirectories(RootDirectory).ToList())
        {
            if (!int.TryParse(Path.GetFileName(yearDir), out var year))
                continue;

            foreach (var monthDir in Directory.EnumerateDirectories(yearDir).ToList())
            {
                if (!int.TryParse(Path.GetFileName(monthDir), out var month))
                    continue;

                foreach (var dayDir in Directory.EnumerateDirectories(monthDir).ToList())
                {
                    if (!int.TryParse(Path.GetFileName(dayDir), out var day))
                        continue;

                    DateOnly date;
                    try
                    {
                        date = new DateOnly(year, month, day);
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        continue;
                    }

                    if (date < cutoff)
                        Directory.Delete(dayDir, recursive: true);
                }

                if (!Directory.EnumerateFileSystemEntries(monthDir).Any())
                    Directory.Delete(monthDir);
            }

            if (!Directory.EnumerateFileSystemEntries(yearDir).Any())
                Directory.Delete(yearDir);
        }
    }

    private string DayFilePath(DateTimeOffset timestamp, string fileName)
    {
        var local = timestamp.ToLocalTime();
        return Path.Combine(
            RootDirectory,
            local.ToString("yyyy"),
            local.ToString("MM"),
            local.ToString("dd"),
            fileName);
    }
}

public sealed record LogDayInfo(DateOnly Date, IReadOnlyList<string> Files);
