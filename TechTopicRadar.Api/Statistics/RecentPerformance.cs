namespace TechTopicRadar.Api.Statistics;

// OverallAverageMs covers every request since the start, the recent ones included.
public record RecentPerformance(string Name, int RecentRequests, double RecentAverageMs, double OverallAverageMs);
