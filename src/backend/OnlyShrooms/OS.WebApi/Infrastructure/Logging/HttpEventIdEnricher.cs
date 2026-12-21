using Serilog.Core;
using Serilog.Events;

namespace OS.WebApi.Infrastructure.Logging;

internal sealed class HttpEventIdEnricher(IHttpContextAccessor httpContextAccessor) : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        var context = httpContextAccessor.HttpContext;
        if (context is null)
            return;

        var eventId = EventIds.Get(context);
        logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty("EventId", eventId));
    }
}
