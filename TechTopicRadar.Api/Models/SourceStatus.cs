namespace TechTopicRadar.Api.Models;

/// <summary>
/// What happened with one source while a response was built.
/// </summary>
/// <param name="Name">Name of the API, e.g. "HackerNews".</param>
/// <param name="Status">How the data was obtained, or why there is none.</param>
/// <param name="ItemCount">
/// Number of items the source returned. Items that do not mention the topic or do not pass the
/// filters are left out later, so the list can hold fewer.
/// </param>
/// <param name="DurationMs">How long the source took, in milliseconds.</param>
/// <param name="Error">A short fixed text such as "Timeout" when something went wrong; otherwise null.</param>
public record SourceStatus(string Name, SourceState Status, int ItemCount, long DurationMs, string? Error);
