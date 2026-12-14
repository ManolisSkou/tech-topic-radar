using Microsoft.AspNetCore.Mvc;

namespace TechTopicRadar.Api.Models;

// Only describes the 503 body for OpenAPI: the controller builds that body with Problem().
/// <summary>
/// The shape of the aggregation endpoint's 503 response: a standard problem document with one
/// extra field that tells what happened with each source.
/// </summary>
public class SourcesUnavailableProblemDetails : ProblemDetails
{
    /// <summary>
    /// The status of every source. Each one is Failed or NotConfigured.
    /// </summary>
    public required IReadOnlyList<SourceStatus> Sources { get; init; }
}
