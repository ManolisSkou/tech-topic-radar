namespace TechTopicRadar.Api.Models;

/// <summary>
/// One API's requests, grouped by how long they took. Every request is in exactly one bucket.
/// </summary>
/// <param name="Fast">Requests faster than the fast threshold (100 ms by default).</param>
/// <param name="Average">Requests from the fast threshold up to and including the slow threshold.</param>
/// <param name="Slow">Requests slower than the slow threshold (200 ms by default).</param>
public record PerformanceBuckets(BucketStatistics Fast, BucketStatistics Average, BucketStatistics Slow);
