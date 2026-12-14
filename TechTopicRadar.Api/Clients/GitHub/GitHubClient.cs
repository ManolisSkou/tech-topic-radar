using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Clients.GitHub;

public class GitHubClient : IExternalApiClient
{
    public const string ApiName = "GitHub";

    private const int MaxItems = 30;

    // Without it GitHub also matches the README and the topics, which are neither shown nor scored here.
    private const string SearchScope = "in:name,description";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private readonly HttpClient _httpClient;
    private readonly GitHubOptions _options;

    public GitHubClient(HttpClient httpClient, IOptions<GitHubOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public string Name => ApiName;

    // GitHub can be searched without a token; a token only raises the rate limit.
    public bool IsConfigured => true;

    public async Task<IReadOnlyList<AggregatedItem>> FetchAsync(string topic, CancellationToken ct)
    {
        // The qualifier is part of the search text, so it is encoded together with the topic.
        var search = Uri.EscapeDataString($"{topic} {SearchScope}");
        var url = $"search/repositories?q={search}&sort=stars&order=desc&per_page={MaxItems}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        }

        using var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<GitHubSearchResponse>(JsonOptions, ct);
        var repositories = body?.Items ?? [];

        var items = new List<AggregatedItem>();

        foreach (var repository in repositories)
        {
            // A repository without a name cannot be shown or scored.
            if (string.IsNullOrWhiteSpace(repository.FullName))
            {
                continue;
            }

            items.Add(new AggregatedItem(
                Source: Name,
                Category: Category.Code,
                Title: repository.FullName,
                Description: repository.Description,
                Url: repository.HtmlUrl,
                // Not updated_at: that changes with every push, so a popular repository would always look new.
                Date: repository.CreatedAt,
                Popularity: repository.StargazersCount,
                Relevance: 0));
        }

        return items;
    }
}
