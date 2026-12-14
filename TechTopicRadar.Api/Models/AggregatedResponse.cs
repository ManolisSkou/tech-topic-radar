namespace TechTopicRadar.Api.Models;

/// <summary>
/// The response of the aggregation endpoint: one page of items plus the status of every source.
/// </summary>
/// <param name="Items">The items on the requested page.</param>
/// <param name="Sources">One entry per external API.</param>
/// <param name="Page">The requested page number, starting at 1.</param>
/// <param name="PageSize">The requested page size.</param>
/// <param name="TotalCount">Number of items that mention the topic and pass the filters, before paging.</param>
/// <param name="GeneratedAt">When this response was built.</param>
public record AggregatedResponse(
    IReadOnlyList<AggregatedItem> Items,
    IReadOnlyList<SourceStatus> Sources,
    int Page,
    int PageSize,
    int TotalCount,
    DateTimeOffset GeneratedAt);
