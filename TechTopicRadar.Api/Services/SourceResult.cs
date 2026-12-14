using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Services;

public record SourceResult(SourceStatus Status, IReadOnlyList<AggregatedItem> Items);
