namespace OS.WebApi.Infrastructure.Logging;

public sealed class LogRetentionHostedService(
    LogFileStore store,
    ILogger<LogRetentionHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Cleanup();
        using var timer = new PeriodicTimer(TimeSpan.FromHours(6));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                Cleanup();
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private void Cleanup()
    {
        try
        {
            store.DeleteExpiredDays();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to delete expired log directories.");
        }
    }
}
