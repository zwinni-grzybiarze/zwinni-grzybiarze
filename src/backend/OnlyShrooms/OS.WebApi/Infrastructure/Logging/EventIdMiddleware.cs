using Serilog.Context;

namespace OS.WebApi.Infrastructure.Logging;

public sealed class EventIdMiddleware(RequestDelegate next, ILogger<EventIdMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[EventIds.HeaderName].FirstOrDefault();
        var eventId = EventIds.Normalize(incoming);
        context.Items[EventIds.ItemKey] = eventId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[EventIds.HeaderName] = eventId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("EventId", eventId))
        {
            await next(context);

            if (context.Response.StatusCode >= 400 && !EventIds.WasLogged(context))
            {
                EventIds.MarkLogged(context);
                using (LogContext.PushProperty("EventId", eventId))
                {
                    logger.LogWarning(
                        "HTTP {StatusCode} {Method} {Path}",
                        context.Response.StatusCode,
                        context.Request.Method,
                        context.Request.Path.Value);
                }
            }
        }
    }
}
