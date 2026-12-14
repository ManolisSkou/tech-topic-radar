using Microsoft.Extensions.Options;
using TechTopicRadar.Api.Infrastructure;
using TechTopicRadar.Api.Models;
using TechTopicRadar.Api.Statistics;

namespace TechTopicRadar.Tests.Statistics;

public class StatisticsServiceTests
{
    [Theory]
    [InlineData(99.9, "fast")]
    [InlineData(100, "average")]
    [InlineData(200, "average")]
    [InlineData(200.1, "slow")]
    public void Record_PutsTheRequestInTheRightBucket(double durationMs, string expectedBucket)
    {
        var service = CreateService("GitHub");

        service.Record("GitHub", Ms(durationMs), succeeded: true);

        var buckets = Assert.Single(service.GetSnapshot()).Buckets;
        Assert.Equal(expectedBucket == "fast" ? 1 : 0, buckets.Fast.RequestCount);
        Assert.Equal(expectedBucket == "average" ? 1 : 0, buckets.Average.RequestCount);
        Assert.Equal(expectedBucket == "slow" ? 1 : 0, buckets.Slow.RequestCount);
    }

    [Fact]
    public void Averages_AreCalculatedPerBucketAndOverall()
    {
        var service = CreateService("GitHub");

        foreach (var durationMs in new[] { 40, 60, 100, 150, 200, 300, 500 })
        {
            service.Record("GitHub", Ms(durationMs), succeeded: true);
        }

        var api = Assert.Single(service.GetSnapshot());
        Assert.Equal(new BucketStatistics(RequestCount: 2, AverageResponseMs: 50), api.Buckets.Fast);
        Assert.Equal(new BucketStatistics(RequestCount: 3, AverageResponseMs: 150), api.Buckets.Average);
        Assert.Equal(new BucketStatistics(RequestCount: 2, AverageResponseMs: 400), api.Buckets.Slow);

        Assert.Equal(7, api.TotalRequests);
        Assert.Equal(192.86, api.AverageResponseMs);
    }

    [Fact]
    public void TenThousandParallelRecords_LoseNothing()
    {
        const int requestCount = 10_000;
        string[] apis = ["GitHub", "HackerNews", "News"];
        double[] durations = [50, 99, 100, 150, 200, 201, 450];

        var oneByOne = CreateService(apis);
        var parallel = CreateService(apis);

        void RecordRequest(StatisticsService service, int i) =>
            service.Record(apis[i % apis.Length], Ms(durations[i % durations.Length]), succeeded: i % 5 != 0);

        for (var i = 0; i < requestCount; i++)
        {
            RecordRequest(oneByOne, i);
        }

        Parallel.For(0, requestCount, i => RecordRequest(parallel, i));

        var snapshot = parallel.GetSnapshot();
        Assert.Equal(oneByOne.GetSnapshot(), snapshot);

        Assert.Equal(requestCount, snapshot.Sum(api => api.TotalRequests));
        Assert.Equal(requestCount / 5, snapshot.Sum(api => api.FailedRequests));
        Assert.All(snapshot, api => Assert.Equal(
            api.TotalRequests,
            api.Buckets.Fast.RequestCount + api.Buckets.Average.RequestCount + api.Buckets.Slow.RequestCount));
    }

    private static StatisticsService CreateService(params string[] registeredApis) =>
        new(
            registeredApis.Select(name => new ExternalApiRegistration(name)),
            Options.Create(new StatisticsOptions()),
            Options.Create(new PerformanceMonitorOptions()),
            TimeProvider.System);

    private static TimeSpan Ms(double milliseconds) => TimeSpan.FromMilliseconds(milliseconds);
}
