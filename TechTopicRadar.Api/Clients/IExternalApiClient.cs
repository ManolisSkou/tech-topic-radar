using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Clients;

public interface IExternalApiClient
{
    string Name { get; }

    // False when a required key is missing. The source is then reported as NotConfigured and not called.
    bool IsConfigured { get; }

    // Clients leave Relevance at 0; it is calculated after all sources have answered.
    Task<IReadOnlyList<AggregatedItem>> FetchAsync(string topic, CancellationToken ct);
}
