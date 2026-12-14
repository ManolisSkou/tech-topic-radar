using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Services;

public interface IAggregationService
{
    Task<AggregatedResponse> AggregateAsync(AggregationQuery query, CancellationToken ct);
}
