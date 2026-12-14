namespace TechTopicRadar.Api.Models;

/// <summary>
/// The requests that fell into one performance bucket.
/// </summary>
/// <param name="RequestCount">How many requests are in the bucket.</param>
/// <param name="AverageResponseMs">Their average duration in milliseconds, with two decimals; 0 when the bucket is empty.</param>
public record BucketStatistics(long RequestCount, double AverageResponseMs);
