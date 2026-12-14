namespace TechTopicRadar.Api.Models;

/// <summary>
/// One result in the combined list. It has the same shape whichever API it came from.
/// </summary>
/// <param name="Source">Name of the API the item came from, e.g. "GitHub".</param>
/// <param name="Category">The kind of content.</param>
/// <param name="Title">Title of the repository, story or article.</param>
/// <param name="Description">Short description, when the API provides one.</param>
/// <param name="Url">Link to the item.</param>
/// <param name="Date">When the item was created or published.</param>
/// <param name="Popularity">Stars or points. Null when the source has no such number.</param>
/// <param name="Relevance">
/// How well the item matches the topic, from 0 to 1. Clients set 0 and the score is filled in
/// later. A returned item always scores above 0: items that do not mention the topic are dropped.
/// </param>
public record AggregatedItem(
    string Source,
    Category Category,
    string Title,
    string? Description,
    string Url,
    DateTimeOffset Date,
    long? Popularity,
    double Relevance);
