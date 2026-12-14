namespace TechTopicRadar.Api.Clients.GitHub;

internal record GitHubSearchResponse(IReadOnlyList<GitHubRepository> Items);

internal record GitHubRepository(
    string? FullName,
    string? Description,
    string HtmlUrl,
    DateTimeOffset CreatedAt,
    long StargazersCount);
