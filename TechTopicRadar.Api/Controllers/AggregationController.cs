using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechTopicRadar.Api.Models;
using TechTopicRadar.Api.Services;

namespace TechTopicRadar.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/aggregation")]
public class AggregationController : ControllerBase
{
    private readonly IAggregationService _aggregationService;

    public AggregationController(IAggregationService aggregationService)
    {
        _aggregationService = aggregationService;
    }

    /// <summary>
    /// Returns one combined, sorted and paged list of what is happening around a topic.
    /// </summary>
    /// <remarks>
    /// The response also lists every source with its status, so a caller can see when one of
    /// them failed and the list is incomplete.
    /// </remarks>
    /// <response code="200">The requested page. An empty list is also a valid result.</response>
    /// <response code="400">A parameter is missing or invalid.</response>
    /// <response code="401">The access token is missing, invalid or expired.</response>
    /// <response code="503">Every source failed or is not configured.</response>
    [HttpGet]
    [ProducesResponseType<AggregatedResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<SourcesUnavailableProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AggregatedResponse>> Get([FromQuery] AggregationQuery query, CancellationToken ct)
    {
        // No ModelState check: [ApiController] has already returned 400 for an invalid query.
        var response = await _aggregationService.AggregateAsync(query, ct);

        // All is also true for an empty list, so an application without any source returns 503 too.
        var noSourceAvailable = response.Sources.All(source =>
            source.Status is SourceState.Failed or SourceState.NotConfigured);

        if (noSourceAvailable)
        {
            // Built with Problem() so the body has type and traceId like every other problem response.
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "No source is available",
                detail: "Every external API failed or is not configured. Try again later.",
                extensions: new Dictionary<string, object?> { ["sources"] = response.Sources });
        }

        return Ok(response);
    }
}
