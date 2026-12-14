using Microsoft.Extensions.Options;
using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Clients.News;

public class NewsClient : IExternalApiClient
{
    public const string ApiName = "News";

    private const int MaxItems = 30;
    private const string ApiKeyHeader = "X-Api-Key";
    private const string RemovedTitle = "[Removed]";

    // NewsAPI lists every package release on pypi.org as an article, which crowds out the real news.
    private const string ExcludedDomains = "pypi.org";

    private readonly HttpClient _httpClient;
    private readonly NewsOptions _options;

    public NewsClient(HttpClient httpClient, IOptions<NewsOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public string Name => ApiName;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ApiKey);

    public async Task<IReadOnlyList<AggregatedItem>> FetchAsync(string topic, CancellationToken ct)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("The NewsAPI key is not configured.");
        }

        // searchIn and sortBy=relevancy keep out articles that mention the topic only in passing.
        var url = $"everything?q={Uri.EscapeDataString(topic)}&searchIn=title,description" +
                  $"&language=en&sortBy=relevancy&excludeDomains={ExcludedDomains}&pageSize={MaxItems}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add(ApiKeyHeader, _options.ApiKey);

        using var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        // No naming policy here: NewsAPI uses camelCase, which the default settings already read.
        var body = await response.Content.ReadFromJsonAsync<NewsSearchResponse>(ct);
        var articles = body?.Articles ?? [];

        var items = new List<AggregatedItem>();

        foreach (var article in articles)
        {
            // An article without a title cannot be shown or scored; "[Removed]" marks a withdrawn one.
            if (string.IsNullOrWhiteSpace(article.Title) || article.Title == RemovedTitle)
            {
                continue;
            }

            items.Add(new AggregatedItem(
                Source: Name,
                Category: Category.News,
                Title: article.Title,
                Description: article.Description,
                Url: article.Url,
                Date: article.PublishedAt,
                Popularity: null,
                Relevance: 0));
        }

        return items;
    }
}
