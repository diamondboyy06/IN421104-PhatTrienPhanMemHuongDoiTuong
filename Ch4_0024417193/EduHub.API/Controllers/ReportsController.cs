using EduHub.Application.Reports;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController(IEventReportQuery report) : ControllerBase
{
    [HttpGet("events")]
    [ProducesResponseType(typeof(IReadOnlyList<EventReportRow>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EventReportRow>>> Events(
        [FromQuery] int minRegistered = 0, CancellationToken ct = default)
        => Ok(await report.GetRegistrationSummaryAsync(Math.Max(minRegistered, 0), ct));
}
