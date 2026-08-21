using Microsoft.AspNetCore.Mvc;
using Zippopotam.Application.Models;
using Zippopotam.Application.Interfaces;

namespace Zippopotam_Server.Controllers;

[ApiController]
[Route("api/stats")]
public class StatsController : ControllerBase
{
    private readonly IStatsService _statsService;

    public StatsController(IStatsService statsService)
    {
        _statsService = statsService;
    }

    /// <summary>
    ///
    /// </summary>
    [HttpGet("countries")]
    [ProducesResponseType(typeof(IReadOnlyList<CountryStat>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CountryStat>>> GetCountryStats(
        [FromQuery(Name = "countryCodes")] string[]? countryCodes,
        CancellationToken cancellationToken)
    {
        var stats = await _statsService.GetCountryStatsAsync(countryCodes, cancellationToken);
        return Ok(stats);
    }
}
