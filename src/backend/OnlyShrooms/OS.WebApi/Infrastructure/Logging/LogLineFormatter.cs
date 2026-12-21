using Serilog.Events;

namespace OS.WebApi.Infrastructure.Logging;

public static class LogLineFormatter
{
    public static string Format(
        DateTimeOffset timestamp,
        string level,
        string eventId,
        string message,
        string? exception = null)
    {
        var local = timestamp.ToLocalTime();
        var line = $"{local:yyyy-MM-dd HH:mm:ss.fff zzz} [{level}] [{eventId}] {message}";
        if (!string.IsNullOrWhiteSpace(exception))
            line += Environment.NewLine + exception.TrimEnd();
        return line + Environment.NewLine;
    }

    public static string Format(LogEvent logEvent)
    {
        var eventId = EventIds.Missing;
        if (logEvent.Properties.TryGetValue("EventId", out var property))
        {
            var raw = property.ToString().Trim('"');
            if (EventIds.IsValid(raw))
                eventId = raw.ToUpperInvariant();
        }

        return Format(
            logEvent.Timestamp,
            LevelToken(logEvent.Level),
            eventId,
            logEvent.RenderMessage(),
            logEvent.Exception?.ToString());
    }

    public static string LevelToken(LogEventLevel level) => level switch
    {
        LogEventLevel.Verbose => "VRB",
        LogEventLevel.Debug => "DBG",
        LogEventLevel.Information => "INF",
        LogEventLevel.Warning => "WRN",
        LogEventLevel.Error => "ERR",
        LogEventLevel.Fatal => "FTL",
        _ => "INF",
    };

    public static string LevelToken(string? level)
    {
        if (string.IsNullOrWhiteSpace(level))
            return "WRN";

        return level.Trim().ToUpperInvariant() switch
        {
            "WARNING" or "WARN" or "WRN" => "WRN",
            "ERROR" or "ERR" => "ERR",
            "FATAL" or "FTL" or "CRITICAL" => "FTL",
            "INFORMATION" or "INFO" or "INF" => "INF",
            "DEBUG" or "DBG" => "DBG",
            _ => "WRN",
        };
    }
}
