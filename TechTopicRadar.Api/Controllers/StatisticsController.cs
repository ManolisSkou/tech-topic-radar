using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechTopicRadar.Api.Models;
using TechTopicRadar.Api.Statistics;

namespace TechTopicRadar.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/statistics")]
public class StatisticsController : ControllerBase
{
    private readonly IStatisticsService _statisticsService;
    private readonly TimeProvider _timeProvider;

    public StatisticsController(IStatisticsService statisticsService, TimeProvider timeProvider)
    {
        _statisticsService = statisticsService;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Returns, for each external API, the number of requests and the average response time,
    /// in total and grouped into fast, average and slow.
    /// </summary>
    /// <remarks>
    /// The numbers count HTTP requests to the external APIs, not calls to this API: a retry is
    /// a request of its own, and an answer from the cache is none. They start at zero whenever
    /// the application starts.
    /// </remarks>
    /// <response code="200">The statistics of every API. An API that was never called is listed with zeros.</response>
    /// <response code="401">The access token is missing, invalid or expired.</response>
    [HttpGet]
    [ProducesResponseType<StatisticsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public ActionResult<StatisticsResponse> Get()
    {
        var response = new StatisticsResponse(_statisticsService.GetSnapshot(), _timeProvider.GetUtcNow());

        return Ok(response);
    }
}
