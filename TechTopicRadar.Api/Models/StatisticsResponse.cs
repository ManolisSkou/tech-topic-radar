namespace TechTopicRadar.Api.Models;

/// <summary>
/// The request statistics of every external API.
/// </summary>
/// <param name="Apis">One entry per API, sorted by name. An API that was never called is listed with zeros.</param>
/// <param name="GeneratedAt">When this response was built.</param>
public record StatisticsResponse(IReadOnlyList<ApiStatistics> Apis, DateTimeOffset GeneratedAt);
