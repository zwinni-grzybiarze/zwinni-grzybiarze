using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OS.Model;
using OS.WebApi.Infrastructure.Logging;
using Serilog.Context;

namespace OS.WebApi.Infrastructure;

internal sealed class ValidationFailedExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ValidationFailedExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ValidationFailedException && exception is not ForbiddenException)
        {
            return false;
        }

        var eventId = EventIds.Get(httpContext);
        EventIds.MarkLogged(httpContext);

        using var _ = LogContext.PushProperty("EventId", eventId);

        if (exception is ForbiddenException)
        {
            logger.LogWarning(exception, "Forbidden");
            httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;

            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Title = "Forbidden",
                    Detail = exception.Message,
                    Extensions = { ["eventId"] = eventId },
                },
            });
        }

        logger.LogWarning(exception, "Validation failed");
        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = exception.Message,
                Extensions = { ["eventId"] = eventId },
            },
        });
    }
}
