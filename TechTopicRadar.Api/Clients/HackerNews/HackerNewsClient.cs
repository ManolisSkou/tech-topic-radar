using System.Text.Json;
using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Clients.HackerNews;

public class HackerNewsClient : IExternalApiClient
{
    public const string ApiName = "HackerNews";

    private const int MaxItems = 30;
    private const string DiscussionPageUrl = "https://news.ycombinator.com/item?id=";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private readonly HttpClient _httpClient;

    public HackerNewsClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public string Name => ApiName;

    // The search API needs no key.
    public bool IsConfigured => true;

    public async Task<IReadOnlyList<AggregatedItem>> FetchAsync(string topic, CancellationToken ct)
    {
        var url = $"search?query={Uri.EscapeDataString(topic)}&tags=story&hitsPerPage={MaxItems}";

        using var response = await _httpClient.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<HackerNewsSearchResponse>(JsonOptions, ct);
        var hits = body?.Hits ?? [];

        var items = new List<AggregatedItem>();

        foreach (var hit in hits)
        {
            // A story without a title cannot be shown or scored.
            if (string.IsNullOrWhiteSpace(hit.Title))
            {
                continue;
            }

            // Text posts have no link of their own, so they link to their discussion page.
            var link = string.IsNullOrWhiteSpace(hit.Url) ? DiscussionPageUrl + hit.ObjectId : hit.Url;

            items.Add(new AggregatedItem(
                Source: Name,
                Category: Category.Discussion,
                Title: hit.Title,
                Description: null,
                Url: link,
                Date: hit.CreatedAt,
                Popularity: hit.Points,
                Relevance: 0));
        }

        return items;
    }
}
