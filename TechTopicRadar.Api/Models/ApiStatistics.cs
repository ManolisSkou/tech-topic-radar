namespace TechTopicRadar.Api.Models;

/// <summary>
/// The request statistics of one external API since the application started.
/// </summary>
/// <param name="Name">Name of the API, e.g. "HackerNews".</param>
/// <param name="TotalRequests">
/// How many HTTP requests were sent to the API. Every retry is a request of its own. An answer
/// from the cache sends no request and is not counted.
/// </param>
/// <param name="FailedRequests">How many of them got no answer or an answer with an error status.</param>
/// <param name="AverageResponseMs">The average duration of all requests in milliseconds, with two decimals.</param>
/// <param name="Buckets">The same requests grouped into fast, average and slow.</param>
public record ApiStatistics(
    string Name,
    long TotalRequests,
    long FailedRequests,
    double AverageResponseMs,
    PerformanceBuckets Buckets);
