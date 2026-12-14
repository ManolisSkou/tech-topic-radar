using System.Text.Json.Serialization;

namespace TechTopicRadar.Api.Clients.HackerNews;

internal record HackerNewsSearchResponse(IReadOnlyList<HackerNewsHit> Hits);

// The id is the one name that is not snake_case in the API, so the naming policy would not find it.
internal record HackerNewsHit(
    [property: JsonPropertyName("objectID")] string ObjectId,
    string? Title,
    string? Url,
    long? Points,
    DateTimeOffset CreatedAt);
