namespace TechTopicRadar.Api.Clients.News;

internal record NewsSearchResponse(IReadOnlyList<NewsArticle> Articles);

internal record NewsArticle(
    string? Title,
    string? Description,
    string Url,
    DateTimeOffset PublishedAt);
