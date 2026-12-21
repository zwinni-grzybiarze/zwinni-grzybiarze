using Serilog.Core;
using Serilog.Events;

namespace OS.WebApi.Infrastructure.Logging;

internal sealed class DailyLogFileSink(string rootDirectory, string fileName) : ILogEventSink
{
    private readonly object _gate = new();

    public void Emit(LogEvent logEvent)
    {
        var local = logEvent.Timestamp.ToLocalTime();
        var path = Path.Combine(
            rootDirectory,
            local.ToString("yyyy"),
            local.ToString("MM"),
            local.ToString("dd"),
            fileName);

        var line = LogLineFormatter.Format(logEvent);
        lock (_gate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(path, line);
        }
    }
}
