using TechTopicRadar.Api.Clients;
using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Services;

public class AggregationService : IAggregationService
{
    private readonly IReadOnlyList<IExternalApiClient> _clients;
    private readonly SourceFetcher _sourceFetcher;
    private readonly TimeProvider _timeProvider;

    public AggregationService(
        IEnumerable<IExternalApiClient> clients,
        SourceFetcher sourceFetcher,
        TimeProvider timeProvider)
    {
        _clients = clients.ToList();
        _sourceFetcher = sourceFetcher;
        _timeProvider = timeProvider;
    }

    public async Task<AggregatedResponse> AggregateAsync(AggregationQuery query, CancellationToken ct)
    {
        // Normalised, so every spelling of a topic shares one cache entry.
        var topic = query.Topic.Trim().ToLowerInvariant();

        // A failing source cannot fail WhenAll: the fetcher reports it as a status and does not throw.
        var fetches = _clients.Select(client => _sourceFetcher.FetchAsync(client, topic, ct));
        var results = await Task.WhenAll(fetches);

        var sources = results.Select(result => result.Status).ToList();
        var allItems = results.SelectMany(result => result.Items);

        var (pageItems, totalCount) = ResultShaper.Shape(allItems, query, topic);

        return new AggregatedResponse(
            Items: pageItems,
            Sources: sources,
            Page: query.Page,
            PageSize: query.PageSize,
            TotalCount: totalCount,
            GeneratedAt: _timeProvider.GetUtcNow());
    }
}
