using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OS.WebApi.Infrastructure.Logging;
using Serilog.Context;

namespace OS.WebApi.Infrastructure;

internal sealed class UnhandledExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILoggerFactory loggerFactory) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var eventId = EventIds.Get(httpContext);
        EventIds.MarkLogged(httpContext);

        using (LogContext.PushProperty("EventId", eventId))
        {
            var backLogger = loggerFactory.CreateLogger("OS.WebApi.Unhandled");
            backLogger.LogError(exception, "Unhandled exception");

            if (IsDatabaseException(exception))
            {
                var databaseLogger = loggerFactory.CreateLogger("OS.Repository.Database");
                databaseLogger.LogError(exception, "Database failure");
            }
        }

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Wystąpił błąd",
                Detail = "Wystąpił nieoczekiwany błąd.",
                Extensions = { ["eventId"] = eventId },
            },
        });
    }

    private static bool IsDatabaseException(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbUpdateException or SqliteException)
                return true;
        }

        return false;
    }
}
