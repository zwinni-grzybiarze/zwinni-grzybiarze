using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OS.Model;
using OS.WebApi.Infrastructure;
using OS.WebApi.Infrastructure.Logging;
using OS.WebApiDto;

namespace OS.WebApi.Controllers;

[ApiController]
[Route("api/admin/logs")]
[Authorize]
[RequireCurrentUser]
public class AdminLogsController(LogFileStore logs) : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<LogDayResponse>> List()
    {
        if (!IsAdmin())
            return Forbid();

        var days = logs.ListDays()
            .Select(day => new LogDayResponse
            {
                Date = day.Date.ToString("yyyy-MM-dd"),
                Files = day.Files,
            })
            .ToList();
        return Ok(days);
    }

    [HttpGet("{year:int}/{month:int}/{day:int}/{source}")]
    public async Task<IActionResult> GetFile(
        int year,
        int month,
        int day,
        string source,
        [FromQuery] bool download,
        CancellationToken cancellationToken)
    {
        if (!IsAdmin())
            return Forbid();

        if (!logs.TryResolveFile(year, month, day, source, out var path, out var downloadName))
            return NotFound();

        if (!System.IO.File.Exists(path))
            return NotFound();

        if (download)
        {
            return PhysicalFile(path, "text/plain; charset=utf-8", downloadName);
        }

        var (content, truncated) = await logs.ReadForViewAsync(path, cancellationToken);
        if (truncated)
            Response.Headers["X-Log-Truncated"] = "true";

        return Content(content, "text/plain; charset=utf-8");
    }

    private bool IsAdmin() =>
        HttpContext.GetRequiredUserContext().Rola == RolaUzytkownika.Admin;
}
